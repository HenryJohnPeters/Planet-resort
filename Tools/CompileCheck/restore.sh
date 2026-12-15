#!/usr/bin/env bash
# Downloads Unity reference assemblies from nuget.org into ./lib (git-ignored).
set -euo pipefail
cd "$(dirname "$0")"
mkdir -p lib .pkg
fetch() { [ -f ".pkg/$2" ] || curl -sSL -o ".pkg/$2" "https://api.nuget.org/v3-flatcontainer/$1"; }
fetch unityengine.modules/2021.3.33/unityengine.modules.2021.3.33.nupkg um.nupkg
fetch unity3d.unityengine.ui/2020.3.21/unity3d.unityengine.ui.2020.3.21.nupkg ui.nupkg
fetch unity3d.sdk/2021.1.14.1/unity3d.sdk.2021.1.14.1.nupkg sdk.nupkg
python3 - <<'PY'
import zipfile, os
z = zipfile.ZipFile('.pkg/um.nupkg')
for n in z.namelist():
    if n.startswith('lib/net45/') and n.endswith('.dll'):
        open('lib/' + os.path.basename(n), 'wb').write(z.read(n))
open('lib/UnityEngine.UI.dll', 'wb').write(zipfile.ZipFile('.pkg/ui.nupkg').read('lib/UnityEngine.UI.dll'))
open('lib/UnityEditor.dll', 'wb').write(zipfile.ZipFile('.pkg/sdk.nupkg').read('lib/UnityEditor.dll'))
print('reference assemblies:', len(os.listdir('lib')))
PY
