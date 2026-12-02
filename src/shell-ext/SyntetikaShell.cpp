// SPDX-License-Identifier: AGPL-3.0-only
// Copyright (c) 2026 Egor Khindikaynen (Nota). See LICENSES/ for license terms.
//
// Explorer context-menu handler for legacy `.nota` project folders. Windows 11 shows
// IExplorerCommand handlers in its modern context menu when a verb points at the handler
// through `ExplorerCommandHandler`; the classic menu uses the same object. The handler only
// offers itself for folders whose name ends in `.nota` and launches the product launcher.

#include <windows.h>
#include <shlobj.h>
#include <shobjidl.h>
#include <shellapi.h>
#include <new>
#include <string>
#include <cwctype>

namespace {

const CLSID kClsid = {0x0881DCDD, 0xFA72, 0x47BC, {0xB4, 0x52, 0x10, 0xA1, 0x17, 0x77, 0x98, 0x5F}};
const wchar_t kTitle[] = L"Open with Syntetika Engine";
const wchar_t kToolTip[] = L"Open this .nota project in Syntetika Engine";

std::wstring ModuleDirectory()
{
    HMODULE module = nullptr;
    GetModuleHandleExW(GET_MODULE_HANDLE_EX_FLAG_FROM_ADDRESS | GET_MODULE_HANDLE_EX_FLAG_UNCHANGED_REFCOUNT,
                       reinterpret_cast<LPCWSTR>(&ModuleDirectory), &module);
    wchar_t path[MAX_PATH] = {};
    GetModuleFileNameW(module, path, ARRAYSIZE(path));
    wchar_t* slash = wcsrchr(path, L'\\');
    if (slash) *slash = L'\0';
    return path;
}

std::wstring LauncherPath()
{
    return ModuleDirectory() + L"\\Syntetika Engine.exe";
}

HRESULT CopyString(const std::wstring& value, LPWSTR* result)
{
    if (!result) return E_POINTER;
    const size_t bytes = (value.size() + 1) * sizeof(wchar_t);
    *result = static_cast<LPWSTR>(CoTaskMemAlloc(bytes));
    if (!*result) return E_OUTOFMEMORY;
    memcpy(*result, value.c_str(), bytes);
    return S_OK;
}

bool EndsWithNota(const std::wstring& path)
{
    if (path.size() < 5) return false;
    std::wstring tail = path.substr(path.size() - 5);
    for (wchar_t& c : tail) c = static_cast<wchar_t>(towlower(c));
    return tail == L".nota";
}

bool IsNotaFolder(IShellItem* item)
{
    if (!item) return false;
    SFGAOF attributes = 0;
    if (FAILED(item->GetAttributes(SFGAO_FOLDER, &attributes)) || !(attributes & SFGAO_FOLDER))
        return false;
    LPWSTR path = nullptr;
    if (FAILED(item->GetDisplayName(SIGDN_FILESYSPATH, &path)) || !path)
        return false;
    const bool matches = EndsWithNota(path);
    CoTaskMemFree(path);
    return matches;
}

bool SelectionHasNotaFolder(IShellItemArray* items)
{
    if (!items) return false;
    DWORD count = 0;
    if (FAILED(items->GetCount(&count))) return false;
    for (DWORD i = 0; i < count; ++i)
    {
        IShellItem* item = nullptr;
        if (FAILED(items->GetItemAt(i, &item)) || !item) continue;
        const bool matches = IsNotaFolder(item);
        item->Release();
        if (matches) return true;
    }
    return false;
}

class ExplorerCommand final : public IExplorerCommand, public IObjectWithSelection, public IInitializeCommand
{
public:
    ExplorerCommand() : refs_(1), selection_(nullptr) {}

    // IUnknown
    IFACEMETHODIMP QueryInterface(REFIID riid, void** result) override
    {
        if (!result) return E_POINTER;
        *result = nullptr;
        if (riid == IID_IUnknown || riid == IID_IExplorerCommand)
            *result = static_cast<IExplorerCommand*>(this);
        else if (riid == IID_IObjectWithSelection)
            *result = static_cast<IObjectWithSelection*>(this);
        else if (riid == IID_IInitializeCommand)
            *result = static_cast<IInitializeCommand*>(this);
        else
            return E_NOINTERFACE;
        AddRef();
        return S_OK;
    }

    IFACEMETHODIMP_(ULONG) AddRef() override { return InterlockedIncrement(&refs_); }

    IFACEMETHODIMP_(ULONG) Release() override
    {
        const ULONG refs = InterlockedDecrement(&refs_);
        if (refs == 0) delete this;
        return refs;
    }

    // IExplorerCommand
    IFACEMETHODIMP GetTitle(IShellItemArray*, LPWSTR* name) override
    {
        return CopyString(kTitle, name);
    }

    IFACEMETHODIMP GetIcon(IShellItemArray*, LPWSTR* icon) override
    {
        return CopyString(LauncherPath() + L",0", icon);
    }

    IFACEMETHODIMP GetToolTip(IShellItemArray*, LPWSTR* tip) override
    {
        return CopyString(kToolTip, tip);
    }

    IFACEMETHODIMP GetCanonicalName(GUID* guid) override
    {
        if (!guid) return E_POINTER;
        *guid = kClsid;
        return S_OK;
    }

    IFACEMETHODIMP GetState(IShellItemArray* items, BOOL, EXPCMDSTATE* state) override
    {
        if (!state) return E_POINTER;
        *state = SelectionHasNotaFolder(items) ? ECS_ENABLED : ECS_HIDDEN;
        return S_OK;
    }

    IFACEMETHODIMP Invoke(IShellItemArray* items, IBindCtx*) override
    {
        if (!items) return E_INVALIDARG;
        const std::wstring launcher = LauncherPath();
        DWORD count = 0;
        if (FAILED(items->GetCount(&count))) return E_FAIL;
        for (DWORD i = 0; i < count; ++i)
        {
            IShellItem* item = nullptr;
            if (FAILED(items->GetItemAt(i, &item)) || !item) continue;
            if (IsNotaFolder(item))
            {
                LPWSTR path = nullptr;
                if (SUCCEEDED(item->GetDisplayName(SIGDN_FILESYSPATH, &path)) && path)
                {
                    const std::wstring arguments = L"\"" + std::wstring(path) + L"\"";
                    ShellExecuteW(nullptr, L"open", launcher.c_str(), arguments.c_str(), nullptr, SW_SHOWNORMAL);
                    CoTaskMemFree(path);
                }
            }
            item->Release();
        }
        return S_OK;
    }

    IFACEMETHODIMP GetFlags(EXPCMDFLAGS* flags) override
    {
        if (!flags) return E_POINTER;
        *flags = static_cast<EXPCMDFLAGS>(0);
        return S_OK;
    }

    IFACEMETHODIMP EnumSubCommands(IEnumExplorerCommand** commands) override
    {
        if (commands) *commands = nullptr;
        return E_NOTIMPL;
    }

    // IObjectWithSelection
    IFACEMETHODIMP SetSelection(IShellItemArray* items) override
    {
        if (selection_) selection_->Release();
        selection_ = items;
        if (selection_) selection_->AddRef();
        return S_OK;
    }

    IFACEMETHODIMP GetSelection(REFIID riid, void** selection) override
    {
        if (!selection) return E_POINTER;
        *selection = nullptr;
        if (!selection_) return E_FAIL;
        return selection_->QueryInterface(riid, selection);
    }

    // IInitializeCommand
    IFACEMETHODIMP Initialize(LPCWSTR, IPropertyBag*) override { return S_OK; }

private:
    ~ExplorerCommand()
    {
        if (selection_) selection_->Release();
    }

    LONG refs_;
    IShellItemArray* selection_;
};

class ClassFactory final : public IClassFactory
{
public:
    ClassFactory() : refs_(1) {}

    IFACEMETHODIMP QueryInterface(REFIID riid, void** result) override
    {
        if (!result) return E_POINTER;
        *result = nullptr;
        if (riid != IID_IUnknown && riid != IID_IClassFactory) return E_NOINTERFACE;
        *result = static_cast<IClassFactory*>(this);
        AddRef();
        return S_OK;
    }

    IFACEMETHODIMP_(ULONG) AddRef() override { return InterlockedIncrement(&refs_); }

    IFACEMETHODIMP_(ULONG) Release() override
    {
        const ULONG refs = InterlockedDecrement(&refs_);
        if (refs == 0) delete this;
        return refs;
    }

    IFACEMETHODIMP CreateInstance(IUnknown* outer, REFIID riid, void** result) override
    {
        if (outer) return CLASS_E_NOAGGREGATION;
        auto* command = new (std::nothrow) ExplorerCommand();
        if (!command) return E_OUTOFMEMORY;
        const HRESULT hr = command->QueryInterface(riid, result);
        command->Release();
        return hr;
    }

    IFACEMETHODIMP LockServer(BOOL lock) override
    {
        if (lock) InterlockedIncrement(&locks_);
        else InterlockedDecrement(&locks_);
        return S_OK;
    }

private:
    LONG refs_;
    static LONG locks_;
};

LONG ClassFactory::locks_ = 0;

} // namespace

STDAPI DllGetClassObject(REFCLSID clsid, REFIID riid, void** result)
{
    if (!IsEqualCLSID(clsid, kClsid)) return CLASS_E_CLASSNOTAVAILABLE;
    auto* factory = new (std::nothrow) ClassFactory();
    if (!factory) return E_OUTOFMEMORY;
    const HRESULT hr = factory->QueryInterface(riid, result);
    factory->Release();
    return hr;
}

STDAPI DllCanUnloadNow()
{
    return S_FALSE;
}
