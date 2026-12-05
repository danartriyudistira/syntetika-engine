// SPDX-License-Identifier: AGPL-3.0-only
//
// Syntetika Engine launcher: starts Nota.App.exe next to it with the same arguments.
// It exists so the Start Menu, file associations and the Program Files folder carry the
// product name while the .NET app keeps its own executable name and single-instance logic.

#include <windows.h>
#include <shellapi.h>

#include <string>

namespace {

void AppendQuoted(std::wstring& out, const wchar_t* arg) {
    out.push_back(L'"');
    int backslashes = 0;
    for (const wchar_t* p = arg; *p; ++p) {
        if (*p == L'\\') {
            ++backslashes;
            continue;
        }
        if (*p == L'"') {
            out.append(static_cast<size_t>(backslashes) * 2 + 1, L'\\');
        } else {
            out.append(static_cast<size_t>(backslashes), L'\\');
        }
        backslashes = 0;
        out.push_back(*p);
    }
    out.append(static_cast<size_t>(backslashes) * 2, L'\\');
    out.push_back(L'"');
}

}  // namespace

int WINAPI wWinMain(HINSTANCE, HINSTANCE, PWSTR, int) {
    wchar_t self[MAX_PATH];
    const DWORD n = GetModuleFileNameW(nullptr, self, MAX_PATH);
    if (n == 0 || n >= MAX_PATH) return 1;

    std::wstring dir(self, n);
    const size_t slash = dir.find_last_of(L"\\/");
    if (slash == std::wstring::npos) return 1;
    dir.resize(slash);

    const std::wstring app = dir + L"\\Nota.App.exe";
    if (GetFileAttributesW(app.c_str()) == INVALID_FILE_ATTRIBUTES) {
        MessageBoxW(nullptr, L"Nota.App.exe was not found next to Syntetika Engine.exe.",
                    L"Syntetika Engine", MB_ICONERROR | MB_OK);
        return 1;
    }

    std::wstring command;
    AppendQuoted(command, app.c_str());

    int argc = 0;
    LPWSTR* argv = CommandLineToArgvW(GetCommandLineW(), &argc);
    if (argv != nullptr) {
        for (int i = 1; i < argc; ++i) {
            command.push_back(L' ');
            AppendQuoted(command, argv[i]);
        }
        LocalFree(argv);
    }

    // The product identity: Nota and the visual engine it starts keep the Syntetika Engine
    // name, data folder and Spout sender. A standalone build leaves it unset.
    SetEnvironmentVariableW(L"SYNTETIKA_PRODUCT", L"1");

    STARTUPINFOW si{};
    si.cb = sizeof(si);
    PROCESS_INFORMATION pi{};
    if (!CreateProcessW(app.c_str(), command.data(), nullptr, nullptr, FALSE, 0, nullptr,
                        dir.c_str(), &si, &pi)) {
        MessageBoxW(nullptr, L"Could not start Nota.App.exe.", L"Syntetika Engine",
                    MB_ICONERROR | MB_OK);
        return 1;
    }
    CloseHandle(pi.hThread);
    CloseHandle(pi.hProcess);
    return 0;
}
