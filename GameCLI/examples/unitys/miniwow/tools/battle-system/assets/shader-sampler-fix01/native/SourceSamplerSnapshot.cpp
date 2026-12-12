// Read-only D3D11 sampler inspection on Unity's render thread. No state-setting API is used.
#include <windows.h>
#include <d3d11.h>
#include <cstdio>
#include <cstring>

static ID3D11Resource* target = nullptr;
static ID3D11Device* device = nullptr;
static volatile LONG completed = 0;
static char snapshot[32768] = "{}";
static SRWLOCK stateLock = SRWLOCK_INIT;

struct ExclusiveState
{
    ExclusiveState() { AcquireSRWLockExclusive(&stateLock); }
    ~ExclusiveState() { ReleaseSRWLockExclusive(&stateLock); }
};

struct SharedState
{
    SharedState() { AcquireSRWLockShared(&stateLock); }
    ~SharedState() { ReleaseSRWLockShared(&stateLock); }
};

extern "C" __declspec(dllexport) int SetTarget(void* texture)
{
    ExclusiveState guard;
    if (target) target->Release();
    if (device) device->Release();
    target = nullptr;
    device = nullptr;
    if (!texture) return 0;
    auto resource = static_cast<ID3D11Resource*>(texture);
    if (FAILED(resource->QueryInterface(__uuidof(ID3D11Resource), reinterpret_cast<void**>(&target)))) return 0;
    target->GetDevice(&device);
    return device ? 1 : 0;
}

extern "C" __declspec(dllexport) void BeginSnapshot()
{
    ExclusiveState guard;
    InterlockedExchange(&completed, 0);
    std::strcpy(snapshot, "{}");
}

static void __stdcall ReadSampler(int marker)
{
    ExclusiveState guard;
    if (!device || !target) return;
    ID3D11DeviceContext* context = nullptr;
    device->GetImmediateContext(&context);
    if (!context) return;
    ID3D11SamplerState* samplers[16] = {};
    ID3D11ShaderResourceView* resources[16] = {};
    context->PSGetSamplers(0, 16, samplers);
    context->PSGetShaderResources(0, 16, resources);
    IUnknown* expected = nullptr;
    target->QueryInterface(__uuidof(IUnknown), reinterpret_cast<void**>(&expected));
    int offset = std::snprintf(snapshot, sizeof(snapshot), "{\"marker\":%d,\"slots\":[", marker);
    for (unsigned slot = 0; slot < 16; ++slot)
    {
        bool match = false;
        if (resources[slot])
        {
            ID3D11Resource* bound = nullptr;
            resources[slot]->GetResource(&bound);
            if (bound)
            {
                IUnknown* identity = nullptr;
                bound->QueryInterface(__uuidof(IUnknown), reinterpret_cast<void**>(&identity));
                match = identity && identity == expected;
                if (identity) identity->Release();
                bound->Release();
            }
        }
        D3D11_SAMPLER_DESC desc = {};
        if (samplers[slot]) samplers[slot]->GetDesc(&desc);
        offset += std::snprintf(snapshot + offset, sizeof(snapshot) - offset,
            "%s{\"slot\":%u,\"hasSampler\":%s,\"hasResource\":%s,\"matchedTarget\":%s,"
            "\"filter\":%u,\"maxAnisotropy\":%u,\"addressU\":%u,\"addressV\":%u,"
            "\"addressW\":%u,\"mipLodBias\":%.9g,\"minLod\":%.9g,\"maxLod\":%.9g}",
            slot ? "," : "", slot, samplers[slot] ? "true" : "false", resources[slot] ? "true" : "false",
            match ? "true" : "false", static_cast<unsigned>(desc.Filter), desc.MaxAnisotropy,
            static_cast<unsigned>(desc.AddressU), static_cast<unsigned>(desc.AddressV),
            static_cast<unsigned>(desc.AddressW), desc.MipLODBias, desc.MinLOD, desc.MaxLOD);
        if (samplers[slot]) samplers[slot]->Release();
        if (resources[slot]) resources[slot]->Release();
    }
    if (expected) expected->Release();
    std::snprintf(snapshot + offset, sizeof(snapshot) - offset, "]}");
    context->Release();
    InterlockedExchange(&completed, marker);
}

extern "C" __declspec(dllexport) void* GetRenderEvent()
{
    return reinterpret_cast<void*>(&ReadSampler);
}

extern "C" __declspec(dllexport) int CopySnapshot(char* buffer, int capacity)
{
    SharedState guard;
    LONG marker = InterlockedCompareExchange(&completed, 0, 0);
    if (!marker || !buffer || capacity <= 0) return 0;
    size_t length = std::strlen(snapshot);
    if (length + 1 > static_cast<size_t>(capacity)) return -1;
    std::memcpy(buffer, snapshot, length + 1);
    return static_cast<int>(marker);
}
