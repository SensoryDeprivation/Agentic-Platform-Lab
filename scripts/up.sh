#!/usr/bin/env bash
# Create the ephemeral EKS cluster (infra/cluster) and point kubectl at it.
# Needs an active SSO session: aws sso login --profile lab
set -euo pipefail

cd "$(dirname "$0")/../infra/cluster"

account=$(aws sts get-caller-identity --query Account --output text)
terraform init -input=false -reconfigure -backend-config="bucket=agentic-platform-lab-tfstate-${account}"
terraform apply

aws eks update-kubeconfig --name "$(terraform output -raw cluster_name)" --region "$(terraform output -raw region)"
kubectl get nodes

# The deploy role can only edit inside this namespace, so it has to exist before the first deploy.
kubectl apply -f ../../deploy/namespace.yaml
