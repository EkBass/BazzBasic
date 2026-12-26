"""Run with Python 3 from any directory after updating reserved-words.xml."""
from pathlib import Path
import json
import xml.etree.ElementTree as ET

root = Path(__file__).resolve().parent
xml = ET.parse(root.parent / 'reserved-words.xml')
groups = {node.tag: set(node.text.upper().strip().split(', '))
          for node in xml.getroot() if node.tag not in ('metadata', 'cli')}
groups['io'].discard('LINE INPUT')  # Both tokens are highlighted separately.
groups['control-flow'].remove('REM')
constants = set()
for category in ('key-constants', 'pad-constants', 'built-in-colors'):
    constants.update(groups.pop(category))
constants.update('BBVER BBBUILD PRG_ROOT PI HPI QPI TAU EULER PHI GRAV GRAV_E AU'.split())
groups['special'] -= constants
patterns = []


def match(scope, regex):
    patterns.append(dict(name=scope + '.bazzbasic', match=regex))


def alternatives(names):
    return '(?i:' + '|'.join(sorted(names)) + ')'


ident = r'[\p{L}_][\p{L}\p{Nd}_]*'
match('comment.line', r"(?:'|\b(?i:REM)\b(?![$#])).*$")
patterns.append(dict(name='string.quoted.double.bazzbasic', begin='"', end='"|$',
                     patterns=[dict(name='constant.character.escape.bazzbasic',
                                    match=r'\\.|""')]))
match('entity.name.label', r'\[[^\]\r\n]+\]')
match('constant.language', r'\b' + alternatives(constants) + '#')
match('constant.other', ident + '#')
match('entity.name.function', r'(?i:(?<=\bFN\s))\s*' + ident + r'\$')
match('variable.other', ident + r'\$')
match('constant.numeric', r'\b\d+(?:\.\d*)?')
for scope, categories in [
    ('keyword.control', ['control-flow']),
    ('keyword.operator.logical', ['logic']),
    ('support.function', sorted(set(groups) - {'control-flow', 'logic'})),
]:
    if scope == 'keyword.operator.logical':
        boolean = {'TRUE', 'FALSE', 'ON', 'OFF'}
        groups['logic'] -= boolean
        match('constant.language.boolean', r'\b' + alternatives(boolean) + r'\b')
    names = set()
    for category in categories:
        names.update(groups.pop(category))
    match(scope, r'\b' + alternatives(names) + r'\b')
match('keyword.operator', r'<>|[<>+*/%-]=?|=')
grammar = dict(name='BazzBasic', scopeName='source.bazzbasic', patterns=patterns)
target = root / 'syntaxes' / 'bazzbasic.tmLanguage.json'
target.parent.mkdir(exist_ok=True)
def write_grammar(path, data):
    text = json.dumps(data, indent=2) + '\n'
    if not path.exists() or path.read_text(encoding='utf-8') != text:
        path.parent.mkdir(parents=True, exist_ok=True)
        path.write_text(text, encoding='utf-8')


write_grammar(target, grammar)
# Visual Studio discovers the extension from the grammar itself.
vs = root.parent / 'VisualStudio' / 'BazzBasic' / 'Syntaxes' / 'BazzBasic.json'
write_grammar(vs, dict(grammar, fileTypes=['bas']))
