import ctypes as c,psutil,sys,json
from pathlib import Path
k=c.WinDLL('kernel32')
k.OpenThread.restype=c.c_void_p
k.GetThreadDescription.argtypes=(c.c_void_p,c.POINTER(c.c_wchar_p))
k.CloseHandle.argtypes=(c.c_void_p,)
k.LocalFree.argtypes=(c.c_void_p,)
def names(pid):
    result={}
    for item in psutil.Process(pid).threads():
        h=k.OpenThread(0x800,False,item.id)
        if not h:continue
        p=c.c_wchar_p()
        if k.GetThreadDescription(h,c.byref(p))>=0:
            result[item.id]=p.value
            k.LocalFree(c.cast(p,c.c_void_p))
        k.CloseHandle(h)
    return result
if __name__=='__main__':
    d=Path(sys.argv[1]);pid=json.loads((d/'launch.json').read_text())[3]
    assert Path(psutil.Process(pid).exe()).is_relative_to(Path('D:/mwcfg23a'))
    labels=names(pid)
    (d/'names.json').write_text(json.dumps(labels))
    print(sorted([(round(t.user_time+t.system_time,2),t.id,labels.get(t.id)) for t in psutil.Process(pid).threads()],reverse=True)[:14])
