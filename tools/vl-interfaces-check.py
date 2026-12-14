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

    left = [name for name in ('IEngineControl',) if name in interfaces]
    report('1.3 Interfaces to remove', left)

    entity = []
    if 'IEngineEntity' in types and 'Render' in operations_of(types['IEngineEntity'][1]):
        entity.append('2.0 IEngineEntity still has Render')
    if 'TextEntity' in types and 'Render' in operations_of(types['TextEntity'][1]):
        entity.append('2.0 TextEntity still has Render')
    root = ET.parse(path).getroot()
    parent = {child: element for element in root.iter() for child in element}
    systems = ('RenderEntities', 'RenderFullscreenQuad', 'RenderLights', 'RenderTextEntity')
    found = set()
    for node in root.iter('Node'):
        name = (node.get('Name') or '').replace(' (Internal)', '')
        if name not in systems or node.find(P + 'Interfaces') is not None:
            continue
        if node.find(P + 'NodeReference') is None or node.find('Patch') is None:
            continue
        owner = parent.get(node)
        while owner is not None and not (owner.tag == 'Node' and owner.get('Name')):
            owner = parent.get(owner)
        found.add(name)
        if owner is None or owner.get('Name') != 'RenderLayer (Internal)':
            where = owner.get('Name') if owner is not None else 'the root'
            entity.append(f'2.1 {name} is in {where}, not in RenderLayer')
    for name in systems:
        if name not in found:
            entity.append(f'STOP: the definition of {name} is missing')
    if any(node.get('Name') == 'RenderAllEntities (Internal)' for node in root.iter('Node')):
        entity.append('2.3 RenderAllEntities is still there')
    report('2 One render system per entity kind', entity)

    shell = [name for name in ('IFilterShader', 'ShaderFilter') if name not in types]
    report('3.1 Filter shell, held (missing types)', shell)

    plain = []
    for name, own in sorted(declared.items()):
        if 'ITextureFilter' in own and name not in SPECIAL_FILTERS and name != 'ShaderFilter':
            plain.append(name)
    report('3.2 and 3.3 Filters, held (still ITextureFilter)', plain)


if __name__ == '__main__':
    main()
