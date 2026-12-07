variable "region" {
  type    = string
  default = "eu-west-1"
}

variable "cluster_name" {
  type    = string
  default = "agentic-platform-lab" # infra/bootstrap scopes the deploy role to this name
}

variable "kubernetes_version" {
  type    = string
  default = "1.37" # EKS default on 7 Dec 2026 (aws eks describe-cluster-versions --default-only)
}

variable "node_instance_type" {
  description = "2 vCPU / 2 GiB, up to 11 pods: enough for the system pods plus the API."
  type        = string
  default     = "t3.small"
}
