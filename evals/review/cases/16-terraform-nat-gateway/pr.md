Closes #116

# feat: node in a private subnet

## What

Adds a private subnet and a NAT gateway so the node can reach ECR without a public IP.

## Acceptance criteria

- [x] The node runs in a private subnet with no public IP
- [x] The node can still pull images from ECR
