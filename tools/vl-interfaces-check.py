# Lists what is left to do in docs/plans/vl-interfaces-plan.md.
# It reads the engine patch and changes nothing.
# Usage: python tools/vl-interfaces-check.py [path to CMiX_ENGINE.Definitions.vl]

import sys
import xml.etree.ElementTree as ET
from pathlib import Path

P = '{property}'
DEFAULT = Path(__file__).resolve().parent.parent / 'CMiX.Engine' / 'CMiX_ENGINE.Definitions.vl'
SPECIAL_FILTERS = {'Ascii', 'Blur', 'Displace', 'Echo', 'Feedback', 'Shadow', 'ShiftRGB'}


def label(node):
    ref = node.find(P + 'NodeReference')
    if ref is None:
        return node.get('Name') or ''
    return '/'.join(c.get('Name') for c in ref if c.get('Name'))


def definition_kind(node):
    ref = node.find(P + 'NodeReference')
    if ref is None:
        return None
    for choice in ref.findall('Choice'):
        if choice.get('Kind') in ('InterfaceDefinition', 'ClassDefinition', 'RecordDefinition'):
            return choice.get('Kind')
    return None


def interfaces_of(node):
    block = node.find(P + 'Interfaces')
    if block is None:
        return []
    return [c.get('Name') for c in block.iter('Choice') if c.get('Kind') == 'InterfaceTypeFlag']


def operations_of(node):
    patch = node.find('Patch')
    if patch is None:
        return []
    return [p.get('Name') for p in patch.findall('Patch') if p.get('Name')]


def load(path):
    root = ET.parse(path).getroot()
    types = {}
    for node in root.iter('Node'):
        kind = definition_kind(node)
        if kind and node.get('Name'):
            types[node.get('Name')] = (kind, node)
    return types


def ancestors(name, declared):
    found = set()
    for parent in declared.get(name, []):
        found.add(parent)
        found |= ancestors(parent, declared)
    return found


def report(title, items):
    mark = 'done' if not items else f'{len(items)} left'
    print(f'{title}: {mark}')
    for item in items:
        print(f'    {item}')


def main():
    path = Path(sys.argv[1]) if len(sys.argv) > 1 else DEFAULT
    types = load(path)
    declared = {name: interfaces_of(node) for name, (_, node) in types.items()}
    interfaces = {name for name, (kind, _) in types.items() if kind == 'InterfaceDefinition'}

    double = []
    for name, own in sorted(declared.items()):
        extra = [i for i in own if any(i in ancestors(j, declared) for j in own if j != i)]
        if extra:
            double.append(f'{name}: remove {", ".join(extra)}')
    report('1.1 Double entries in Interfaces', double)

    again = []
    for name in sorted(interfaces):
        inherited = set()
        for parent in ancestors(name, declared):
            if parent in types:
                inherited |= set(operations_of(types[parent][1]))
        repeated = sorted(set(operations_of(types[name][1])) & inherited)
        if repeated:
            again.append(f'{name}: remove {", ".join(repeated)}')
    report('1.2 Operations declared again', again)

    left = [name for name in ('IEngineControl', 'ISignal') if name in interfaces]
    report('1.3 Interfaces to remove', left)

    entity = []
    if 'IEngineEntity' in types and 'Render' not in operations_of(types['IEngineEntity'][1]):
        entity.append('IEngineEntity has no Render')
    if 'TextEntity' in declared and 'IEngineEntity' not in declared['TextEntity']:
        entity.append('TextEntity does not implement IEngineEntity')
    root = ET.parse(path).getroot()
    pin_node = {}
    for node in root.iter('Node'):
        for pin in node.findall('Pin'):
            pin_node[pin.get('Id')] = label(node)
    targets = {}
    for link in root.iter('Link'):
        ids = link.get('Ids').split(',')
        targets.setdefault(ids[0], []).append(ids[1])
    render_nodes = ('RenderEntities', 'RenderFullscreenQuad', 'RenderLights', 'RenderTextEntity')
    for node in root.iter('Node'):
        if node.get('Name') != 'RenderAllEntities (Internal)':
            continue
        for cast in node.iter('Node'):
            if not label(cast).endswith('CastAs'):
                continue
            outputs = [p.get('Id') for p in cast.findall('Pin') if 'Output' in p.get('Kind')]
            reached = [pin_node.get(t, '') for o in outputs for t in targets.get(o, [])]
            for name in render_nodes:
                if f'Node/{name}' in reached:
                    entity.append(f'RenderAllEntities casts to the type of {name}')
    report('2 Entities render themselves', entity)

    shell = [name for name in ('IFilterShader', 'ShaderFilter') if name not in types]
    report('3.1 Filter shell (missing types)', shell)

    plain = []
    for name, own in sorted(declared.items()):
        if 'ITextureFilter' in own and name not in SPECIAL_FILTERS and name != 'ShaderFilter':
            plain.append(name)
    report('3.2 and 3.3 Plain filters still ITextureFilter', plain)


if __name__ == '__main__':
    main()
