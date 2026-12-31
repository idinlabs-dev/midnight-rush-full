#!/bin/bash
# unity-exec.sh <Method> <logfile> [extra args...]
METHOD="$1"; LOG="$2"; shift 2
exec unshare -rm bash -c '
mount -t tmpfs -o size=2G tmpfs /dev/shm
mkdir -p /tmp/unity-private && chmod 700 /tmp/unity-private
export TMPDIR=/tmp/unity-private
export SDKMANAGER_OPTS="$(cat $HOME/.java-proxy-opts 2>/dev/null)"
export GRADLE_USER_HOME="$HOME/workspace/karawang-game/.gradle-home"
unset http_proxy https_proxy HTTP_PROXY HTTPS_PROXY all_proxy ALL_PROXY
exec xvfb-run -a -s "-screen 0 1280x800x24" "$HOME/workspace/unity-free/editors/6000.7.1f1/Editor/Unity" \
  -batchmode -projectPath "$HOME/workspace/midnight-rush/project" \
  -executeMethod "$1" -logFile "$2" -quit "${@:3}"
' _ "$METHOD" "$LOG" "$@"
