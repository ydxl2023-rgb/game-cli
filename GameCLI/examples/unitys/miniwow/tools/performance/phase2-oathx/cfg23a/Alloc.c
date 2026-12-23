// Only loaded by the instrumented Mono Player.
typedef unsigned long DWORD;
__declspec(dllimport) void* __stdcall GetModuleHandleA(const char*);
__declspec(dllimport) void* __stdcall GetProcAddress(void*,const char*);
__declspec(dllimport) DWORD __stdcall GetCurrentThreadId(void);
static DWORD owner;
static unsigned long long total;
static unsigned int (*sizeOf)(void*);
static void allocated(void* p,void* obj){
    if(GetCurrentThreadId()==owner && obj)total+=sizeOf(obj);
}
__declspec(dllexport) unsigned long long Bytes(void){return total;}
__declspec(dllexport) int Install(void){
    void* m=GetModuleHandleA("mono-2.0-bdwgc.dll");
    if(!m)return -1;
    void* (*create)(void*)=(void*)GetProcAddress(m,"mono_profiler_create");
    void (*set)(void*,void*)=(void*)GetProcAddress(m,"mono_profiler_set_gc_allocation_callback");
    int (*enable)(void)=(void*)GetProcAddress(m,"mono_profiler_enable_allocations");
    sizeOf=(void*)GetProcAddress(m,"mono_object_get_size");
    if(!create||!set||!sizeOf||!enable)return -2;
    owner=GetCurrentThreadId();
    void* profile=create(&total);
    set(profile,allocated);
    return enable();
}
