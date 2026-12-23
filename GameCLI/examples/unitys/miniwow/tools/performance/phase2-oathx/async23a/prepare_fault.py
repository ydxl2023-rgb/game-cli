from pathlib import Path
src=Path(__file__).with_name('run.py').read_text()
src=src[:src.index("    add('wait',10")] + """    assert mode=='A4' and scenario=='fail'
    add('wait',6)
    add('check Login',1)
""" + src[src.index("    add('exit',0)"):]
src=src[:src.index("    if (folder/'miniwow.db').exists():")] + """    safety.protect(label+'after')
    assert json.loads((safety.here/(label+'after.json')).read_text())['match']
    notes=(folder/'notes.tsv').read_text(encoding='utf-8-sig')
    assert 'check Login\\tFalse' in notes and 'FAIL' not in notes
    assert not (folder/'miniwow.db').exists()
    data=(folder/'startup.tsv').read_text().splitlines()
    assert data[1].split()[-1]=='False' and data[1].split()[3]=='0'
    assert 'MINIWOW_CONFIG_LOAD_FAILED' in (folder/'game.log').read_text(errors='replace')
    print('Failure branch confirmed',flush=True)
"""
Path(__file__).with_name('failrun.py').write_text(src)
