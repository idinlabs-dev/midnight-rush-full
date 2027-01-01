#!/usr/bin/env python3
"""python3 tools/uji/jalankan.py <folder Assets> [dotnet]  — butuh .NET SDK 8."""
import os, re, shutil, subprocess, sys, tempfile
sini = os.path.dirname(os.path.abspath(__file__))
aset = os.path.abspath(sys.argv[1]); dotnet = sys.argv[2] if len(sys.argv) > 2 else "dotnet"
S = os.path.join(aset, "Scripts")
kerja = tempfile.mkdtemp()

def blok(file, awal):  # ambil satu deklarasi kelas dari sumber asli
    s = open(os.path.join(S, file), encoding="utf-8").read()
    i = s.index(awal); j = s.index("{", i); d = 0
    for k in range(j, len(s)):
        d += {"{": 1, "}": -1}.get(s[k], 0)
        if d == 0:
            return s[i:k + 1]

open(os.path.join(kerja, "Potongan.cs"), "w").write(
    "using System.Collections.Generic;\nusing UnityEngine;\nnamespace MidnightRush {\n" + blok("Track.cs", "public class Spline") +
    "\n}\nnamespace MidnightRush.Arenas {\n" + blok("Arenas/ArenaBukitHalimun.cs", "public static class MRArenaResmi") + "\n}\n")
berkas = [os.path.join(sini, "ShimUnity.cs"), os.path.join(sini, "UjiArenaRaja.cs")] + [os.path.join(S, f) for f in (
    "ArenaRaja/MRArenaRajaDaftar.cs", "ArenaRaja/MRArenaRajaRute.cs", "Blacklist/MRPembalapAI.cs", "Blacklist/MRRubberBand.cs")]
for f in berkas:
    shutil.copy(f, kerja)
open(os.path.join(kerja, "u.csproj"), "w").write('<Project Sdk="Microsoft.NET.Sdk"><PropertyGroup><OutputType>Exe</OutputType>'
    '<TargetFramework>net8.0</TargetFramework></PropertyGroup></Project>')
sys.exit(subprocess.call([dotnet, "run", "--", os.path.join(aset, "Resources")], cwd=kerja))
