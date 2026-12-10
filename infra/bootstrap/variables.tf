variable "region" {
  type    = string
  default = "eu-west-1"
}

variable "github_repo" {
  # The repo has immutable OIDC subject claims, so the sub carries owner and repo IDs: a deleted and
  # re-created repo with the same name gets a new ID and can't assume the role. Copy the value from
  # sub_claim_prefix in: gh api "repos/{owner}/{repo}/actions/oidc/customization/sub"
  description = "Repo allowed to assume the deploy role, as owner@owner_id/repo@repo_id (case-sensitive)."
  type        = string
  default     = "SensoryDeprivation@44586327/Agentic-Platform-Lab@1464505549"
}

variable "cluster_name" {
  description = "Name of the ephemeral EKS cluster in infra/cluster; the deploy role may describe it."
  type        = string
  default     = "agentic-platform-lab"
}
