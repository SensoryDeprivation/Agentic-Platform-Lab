terraform {
  required_version = ">= 1.10"

  required_providers {
    aws = {
      source  = "hashicorp/aws"
      version = "~> 6.75"
    }
  }

  # Bucket is passed at init time by scripts/up.sh and scripts/down.sh.
  backend "s3" {
    key          = "cluster/terraform.tfstate"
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
      Stack     = "cluster"
      ManagedBy = "terraform"
    }
  }
}
