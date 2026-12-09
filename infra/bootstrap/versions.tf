terraform {
  required_version = ">= 1.10" # S3 native state locking (use_lockfile)

  required_providers {
    aws = {
      source  = "hashicorp/aws"
      version = "~> 6.75"
    }
  }

  # The bucket name contains the account ID, which stays out of the repo:
  # terraform init -backend-config="bucket=agentic-platform-lab-tfstate-<account id>"
  # The very first apply runs on local state, because this stack creates the bucket (see docs/notes.md, #4).
  backend "s3" {
    key          = "bootstrap/terraform.tfstate"
    region       = "eu-west-1"
    use_lockfile = true
    encrypt      = true
  }
}

provider "aws" {
  region = var.region

  default_tags {
    tags = {
      Project   = "agentic-platform-lab"
      Stack     = "bootstrap"
      ManagedBy = "terraform"
    }
  }
}
