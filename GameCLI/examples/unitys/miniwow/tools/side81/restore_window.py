import ctypes as c,sys
u=c.windll.user32
h=int(sys.argv[1])
assert h and u.IsWindow(h)
if u.IsIconic(h):
    print('restoring minimized Unity')
    u.ShowWindowAsync(h,4)
