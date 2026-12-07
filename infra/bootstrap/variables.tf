variable "region" {
  type    = string
  default = "eu-west-1"
}

variable "github_repo" {
  description = "owner/repo allowed to assume the deploy role. The OIDC sub claim is case-sensitive, so match GitHub's casing."
  type        = string
  default     = "SensoryDeprivation/Agentic-Platform-Lab"
}

variable "cluster_name" {
  description = "Name of the ephemeral EKS cluster in infra/cluster; the deploy role may describe it."
  type        = string
  default     = "agentic-platform-lab"
}
