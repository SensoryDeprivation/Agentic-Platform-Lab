data "aws_caller_identity" "current" {}

locals {
  account_id = data.aws_caller_identity.current.account_id
}

# --- Terraform state ---------------------------------------------------------
# One bucket for both stacks. Bucket names are global, so the account ID keeps it unique.
# New buckets already get SSE-S3 encryption and Block Public Access by default; the
# explicit block below documents that intent.

resource "aws_s3_bucket" "tfstate" {
  bucket = "agentic-platform-lab-tfstate-${local.account_id}"

  lifecycle {
    prevent_destroy = true
  }
}

resource "aws_s3_bucket_versioning" "tfstate" {
  bucket = aws_s3_bucket.tfstate.id

  versioning_configuration {
    status = "Enabled" # lets you recover an overwritten or corrupted state file
  }
}

resource "aws_s3_bucket_public_access_block" "tfstate" {
  bucket = aws_s3_bucket.tfstate.id

  block_public_acls       = true
  block_public_policy     = true
  ignore_public_acls      = true
  restrict_public_buckets = true
}

# --- Container registry ------------------------------------------------------

resource "aws_ecr_repository" "api" {
  name = "agentic-platform-lab/api"

  image_scanning_configuration {
    scan_on_push = true
  }
}

resource "aws_ecr_lifecycle_policy" "api" {
  repository = aws_ecr_repository.api.name

  policy = jsonencode({
    rules = [{
      rulePriority = 1
      description  = "Keep the 10 most recent images"
      selection = {
        tagStatus   = "any"
        countType   = "imageCountMoreThan"
        countNumber = 10
      }
      action = { type = "expire" }
    }]
  })
}

# --- GitHub Actions OIDC -----------------------------------------------------
# Azure analogy: the OIDC provider + role trust policy is an Entra app registration with a
# federated credential; the role is what the workflow "logs in as" (no client secret).

resource "aws_iam_openid_connect_provider" "github" {
  url            = "https://token.actions.githubusercontent.com"
  client_id_list = ["sts.amazonaws.com"]
  # No thumbprint_list: AWS validates GitHub's certificate against its trusted CAs.
}

# Shared by the deploy role and the Claude agent role: both run from workflows on main.
# issue_comment workflows always run from the default branch, so @claude gets the same sub.
data "aws_iam_policy_document" "github_main_trust" {
  statement {
    actions = ["sts:AssumeRoleWithWebIdentity"]

    principals {
      type        = "Federated"
      identifiers = [aws_iam_openid_connect_provider.github.arn]
    }

    condition {
      test     = "StringEquals"
      variable = "token.actions.githubusercontent.com:aud"
      values   = ["sts.amazonaws.com"]
    }

    # Only workflows running on main in this repo. Without a sub condition, any GitHub repo
    # could assume the role.
    condition {
      test     = "StringEquals"
      variable = "token.actions.githubusercontent.com:sub"
      values   = ["repo:${var.github_repo}:ref:refs/heads/main"]
    }
  }
}

resource "aws_iam_role" "deploy" {
  name               = "github-deploy"
  assume_role_policy = data.aws_iam_policy_document.github_main_trust.json
}

data "aws_iam_policy_document" "deploy" {
  statement {
    sid       = "EcrLogin"
    actions   = ["ecr:GetAuthorizationToken"] # account-level action, can't be scoped to a repo
    resources = ["*"]
  }

  statement {
    sid = "EcrPushPull"
    actions = [
      "ecr:BatchCheckLayerAvailability",
      "ecr:BatchGetImage",
      "ecr:CompleteLayerUpload",
      "ecr:GetDownloadUrlForLayer",
      "ecr:InitiateLayerUpload",
      "ecr:PutImage",
      "ecr:UploadLayerPart",
    ]
    resources = [aws_ecr_repository.api.arn]
  }

  # Enough for `aws eks update-kubeconfig`. What the role may do inside the cluster comes
  # from an EKS access entry in infra/cluster (issue #5).
  statement {
    sid       = "EksDescribe"
    actions   = ["eks:DescribeCluster"]
    resources = ["arn:aws:eks:${var.region}:${local.account_id}:cluster/${var.cluster_name}"]
  }
}

resource "aws_iam_role_policy" "deploy" {
  name   = "ecr-push-eks-describe"
  role   = aws_iam_role.deploy.id
  policy = data.aws_iam_policy_document.deploy.json
}

# --- Claude agent (issue #6) -------------------------------------------------
# The @claude workflow calls Claude on Bedrock with this role's temporary credentials, so no
# model API key is stored anywhere. Azure analogy: a second federated credential on its own app
# registration, scoped to Azure OpenAI instead of ACR/AKS.

resource "aws_iam_role" "claude_agent" {
  name               = "github-claude-agent"
  assume_role_policy = data.aws_iam_policy_document.github_main_trust.json
}

data "aws_iam_policy_document" "claude_agent" {
  # EU cross-region inference profiles (eu.anthropic.*) route each request to an EU region, so
  # the role needs the profile in this region plus the underlying model in any EU region.
  statement {
    sid     = "InvokeClaudeInEu"
    actions = ["bedrock:InvokeModel", "bedrock:InvokeModelWithResponseStream"]
    resources = [
      "arn:aws:bedrock:${var.region}:${local.account_id}:inference-profile/eu.anthropic.*",
      "arn:aws:bedrock:eu-*::foundation-model/anthropic.*",
    ]
  }

  statement {
    sid       = "ReadInferenceProfiles"
    actions   = ["bedrock:GetInferenceProfile", "bedrock:ListInferenceProfiles"]
    resources = ["*"]
  }
}

resource "aws_iam_role_policy" "claude_agent" {
  name   = "bedrock-invoke-claude"
  role   = aws_iam_role.claude_agent.id
  policy = data.aws_iam_policy_document.claude_agent.json
}
