#pragma once

#include <windows.h>

namespace matrix_native {

struct RuntimeState;

struct RuntimeContext {
    HMODULE module = nullptr;
    RuntimeState* state = nullptr;
};

DWORD WINAPI BootstrapWorker(LPVOID param);

}
