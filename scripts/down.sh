#!/usr/bin/env bash
# Destroy the ephemeral EKS cluster. Bootstrap (state bucket, ECR, OIDC role) stays.
set -euo pipefail

cd "$(dirname "$0")/../infra/cluster"

account=$(aws sts get-caller-identity --query Account --output text)
terraform init -input=false -reconfigure -backend-config="bucket=agentic-platform-lab-tfstate-${account}"
terraform destroy
