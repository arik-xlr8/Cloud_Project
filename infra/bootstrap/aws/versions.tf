# Phase 3A: starts with local state; no resource creation has been executed.
terraform {
  required_version = ">= 1.17.3, < 1.18.0"

  required_providers {
    aws = {
      source  = "hashicorp/aws"
      version = "~> 6.75.0"
    }
  }
}

provider "aws" {
  region              = "eu-north-1"
  allowed_account_ids = [var.aws_account_id]
  default_tags { tags = local.tags }
}

