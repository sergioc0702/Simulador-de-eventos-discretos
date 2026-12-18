"""Check the published graph against the solution, including linked source files."""
import json
import re
import subprocess
import xml.etree.ElementTree as ET
from pathlib import Path

root = Path(__file__).resolve().parents[1]
html = (root/'docs/arquitectura.html').read_text(encoding='utf-8')
data = json.loads(re.search(r'<script type="application/json" id="graph">(.*?)</script>',html,re.S)[1])
projects = {p['path']:p for p in data}
paths = {p.get('Path') for p in ET.parse(root/'Simulador.slnx').iter('Project')}
assert set(projects) == paths and len(data) == len(paths)
tracked = set(subprocess.check_output(['git','ls-files','*.cs','*.xaml'],cwd=root,encoding='utf-8').splitlines())
covered = set()
for path, proj in projects.items():
    here = (root/path).parent
    def includes(tag):
        return {(here/x.attrib['Include']).resolve().relative_to(root).as_posix()
                for x in ET.parse(root/path).iter(tag) if 'Include' in x.attrib}
    assert includes('ProjectReference') == {projects[p]['path'] for p in proj['refs']}, path
    assert set(proj['files']) == {f for f in tracked if f.startswith(here.relative_to(root).as_posix()+'/')} | includes('Compile'), path
    covered.update(proj['files'])
assert covered == {f for f in tracked if f.split('/')[0] in {p.split('/')[0] for p in paths}}
print(len(projects),'proyectos,',sum(len(x['refs']) for x in data),'referencias,',len(covered),'archivos únicos')
