"""Low-frequency Windows PDH observations for the ledger replay window."""
import csv, ctypes as c, threading, time
from contextlib import contextmanager

class Value(c.Structure):
    _fields_=[('status',c.c_ulong),('number',c.c_double)]

@contextmanager
def watch(output,drive):
    query=c.c_void_p()
    pdh=c.WinDLL('pdh.dll')
    if pdh.PdhOpenQueryW(None,None,c.byref(query)):
        raise OSError('PDH unavailable')
    names=['cpu_pct','queue','avg_write_s','writes_per_s','write_B_per_s','read_B_per_s']
    counters=[r'\Processor(_Total)\% Processor Time']+[rf'\LogicalDisk({drive})\{metric}' for metric in [
        'Current Disk Queue Length','Avg. Disk sec/Write','Disk Writes/sec','Disk Write Bytes/sec','Disk Read Bytes/sec']]
    try:
        handles=[]
        for path in counters:
            handle=c.c_void_p()
            if pdh.PdhAddEnglishCounterW(query,path,None,c.byref(handle)):
                raise OSError('PDH counter unavailable '+path)
            handles.append(handle)
        stop=threading.Event()
        pdh.PdhCollectQueryData(query)
        def sample():
            with output.open('x',newline='') as f:
                log=csv.writer(f,lineterminator='\n')
                log.writerow(['unix_ms',*names])
                while not stop.wait(.5):
                    if pdh.PdhCollectQueryData(query):continue
                    row=[int(time.time()*1000)]
                    for handle in handles:
                        value=Value()
                        result=pdh.PdhGetFormattedCounterValue(handle,0x200,None,c.byref(value))
                        row.append(value.number if result==0 and value.status in [0,1] else '')
                    log.writerow(row)
        thread=threading.Thread(target=sample,daemon=True)
        thread.start()
        try:
            yield
        finally:
            stop.set()
            thread.join()
    finally:
        pdh.PdhCloseQuery(query)
