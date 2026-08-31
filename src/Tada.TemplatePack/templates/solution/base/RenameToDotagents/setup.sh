#!/usr/bin/env bash
set -euo pipefail

############################################################
# Help                                                     #
############################################################
Help() {
  # Display Help
  echo "config claude for sauron"
  echo
  echo "For more info go to https://github.com/swipedon/sauron/docs/claude.md"
  echo
}

source "$(dirname "$(readlink -f "$BASH_SOURCE")")/../.scripts/common.sh"

get_script_directory() {
  echo "$(cd "$(dirname "${BASH_SOURCE[1]}")" && pwd)"
}

get_file_path() {
  local filename="$1"
  local script_dir
  script_dir=$(get_script_directory)
  if [[ "$filename" == /* ]]; then
    echo "$filename" # Absolute path
  else
    echo "$script_dir/$filename" # Relative to script directory
  fi
}

while getopts "h" option; do
  case $option in
  h) # display Help
    Help
    exit
    ;;
  \?) # Invalid option
    echo "Error: Invalid option"
    exit
    ;;
  esac
done

npm install -g @anthropic-ai/claude-code

claude mcp add --transport sse linear-server https://mcp.linear.app/sse
claude mcp add --transport sse github https://mcp.github.com/sse

claude mcp list

log_success "Claude is ready for use in sauron"