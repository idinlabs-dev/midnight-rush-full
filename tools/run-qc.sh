#!/bin/bash
set -u
cd "$HOME/workspace/midnight-rush"
mkdir -p qc/v031
rm -f qc/v031/*.png qc/v031/qc-result.txt
Xvfb :78 -screen 0 1600x720x24 > qc/v031/xvfb.log 2>&1 &
XVFB_PID=$!
sleep 1
export DISPLAY=:78 LIBGL_ALWAYS_SOFTWARE=1 GALLIUM_DRIVER=llvmpipe
timeout 2400 ./qc-build/MidnightRushQc.x86_64 -force-glcore -screen-width 1600 -screen-height 720 -screen-fullscreen 0 -logFile "$PWD/qc/v031/Player.log" -qcBot -qcOut "$PWD/qc/v031" > qc/v031/stdout.log 2>&1
EXIT=$?
kill $XVFB_PID 2>/dev/null
echo "qc_exit=$EXIT"
ls qc/v031/
grep -E "\[QC\]|MR_ARENA|MR_ENV|Exception|NullReference" qc/v031/Player.log | head -60
