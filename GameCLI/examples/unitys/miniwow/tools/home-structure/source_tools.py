"""Extract existing Home responsibilities without changing their economic commit boundary."""
from migrate import *

S = CLIENT / 'Assets/Scripts'

def read(path):
    return (S / path).read_text(encoding='utf-8-sig')

def write(path, value):
    target = S / path
    target.parent.mkdir(parents=True, exist_ok=True)
    target.write_text(value.rstrip() + '\n', encoding='utf-8', newline='\r\n')

def method(source, name):
    match = re.search(r'^    (?:public|private|internal|protected) [^\n]*\b' + name + r'\(', source, re.M)
    assert match, name
    start = source.rfind('    /// <summary>', 0, match.start())
    pos = source.index('{', match.end())
    depth = 1
    end = pos + 1
    while depth:
        if source[end] == '{': depth += 1
        if source[end] == '}': depth -= 1
        end += 1
    return start, end, source[start:end]

def remove(source, name):
    start, end, value = method(source, name)
    return source[:start] + source[end:].lstrip('\n'), value
