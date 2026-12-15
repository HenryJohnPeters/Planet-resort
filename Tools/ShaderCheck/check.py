#!/usr/bin/env python3
"""Type-checks the HLSL inside every .shader under Resources/Shaders with glslang.

Unity's own compiler is the authority; this catches typos, type errors and missing semantics early when no
Editor is available. Usage: python3 Tools/ShaderCheck/check.py
"""
import os, re, subprocess, sys, tempfile

here = os.path.dirname(os.path.abspath(__file__))
shader_dir = os.path.join(here, '..', '..', 'Assets', 'PlanetResort', 'Resources', 'Shaders')
stub = open(os.path.join(here, 'UnityStub.hlsl')).read()
failures = 0

def include(text, seen=()):
    def repl(m):
        name = m.group(1)
        if name == 'UnityCG.cginc' or name.startswith('Unity'):
            return ''
        path = os.path.join(shader_dir, name)
        if name in seen or not os.path.exists(path):
            return ''
        return include(open(path).read(), seen + (name,))
    return re.sub(r'#include\s+"([^"]+)"', repl, text)

for fn in sorted(os.listdir(shader_dir)):
    if not fn.endswith('.shader'):
        continue
    src = open(os.path.join(shader_dir, fn)).read()
    if src.count('{') != src.count('}'):
        print(f'FAIL {fn}: unbalanced braces'); failures += 1
    blocks = re.findall(r'CGPROGRAM(.*?)ENDCG', src, re.S)
    if not blocks:
        print(f'FAIL {fn}: no CGPROGRAM block'); failures += 1; continue
    for i, body in enumerate(blocks):
        vert = re.search(r'#pragma\s+vertex\s+(\w+)', body)
        frag = re.search(r'#pragma\s+fragment\s+(\w+)', body)
        code = stub + '\n' + include(re.sub(r'#pragma[^\n]*', '', body))
        for stage, entry in (('vert', vert), ('frag', frag)):
            if not entry:
                print(f'FAIL {fn} pass {i}: missing #pragma for {stage}'); failures += 1; continue
            with tempfile.NamedTemporaryFile('w', suffix='.' + stage, delete=False) as f:
                f.write(code)
            r = subprocess.run(['glslangValidator', '-D', '-S', stage, '-e', entry.group(1), '--hlsl-iomap', '--auto-map-bindings', '--auto-map-locations', '-V', '-o', os.devnull, f.name],
                               capture_output=True, text=True)
            os.unlink(f.name)
            out = (r.stdout + r.stderr).strip()
            if r.returncode != 0:
                failures += 1
                print(f'FAIL {fn} pass {i} {stage}:')
                for line in out.splitlines()[:12]:
                    print('   ', line.replace(f.name, fn))
            else:
                print(f'ok   {fn} pass {i} {stage}')
sys.exit(1 if failures else 0)
