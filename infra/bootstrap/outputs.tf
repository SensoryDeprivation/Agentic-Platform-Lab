output "state_bucket" {
  value = aws_s3_bucket.tfstate.bucket
}

output "ecr_repository_url" {
  value = aws_ecr_repository.api.repository_url
}

output "deploy_role_arn" {
  description = "Set as the AWS_DEPLOY_ROLE_ARN repo variable in issue #5."
  value       = aws_iam_role.deploy.arn
}

output "claude_agent_role_arn" {
  description = "Set as the AWS_CLAUDE_ROLE_ARN repo variable in issue #6."
  value       = aws_iam_role.claude_agent.arn
}
