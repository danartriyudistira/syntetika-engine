#include "TouchMode.h"

int tuc_set_device_mode(IOHIDDeviceRef device, int mode, int *previous) {
    if (!device) return -1;
    CFTypeRef copied = IOHIDDeviceCopyMatchingElements(device, NULL, 0);
    if (!copied) return -2;
    CFArrayRef elements = (CFArrayRef)copied;
    int result = -3;
    for (CFIndex i = 0; i < CFArrayGetCount(elements); i++) {
        IOHIDElementRef e = (IOHIDElementRef)CFArrayGetValueAtIndex(elements, i);
        if (!e) continue;
        if (IOHIDElementGetUsagePage(e) != kHIDPage_Digitizer) continue;
        if (IOHIDElementGetUsage(e) != 0x52) continue;
        if (IOHIDElementGetType(e) != kIOHIDElementTypeFeature) continue;
        IOHIDValueRef old = NULL;
        if (IOHIDDeviceGetValue(device, e, &old) == kIOReturnSuccess && old && previous)
            *previous = (int)IOHIDValueGetIntegerValue(old);
        IOHIDValueRef next = IOHIDValueCreateWithIntegerValue(kCFAllocatorDefault, e, 0, mode);
        result = (int)IOHIDDeviceSetValue(device, e, next);
        if (next) CFRelease(next);
        break;
    }
    CFRelease(elements);
    return result;
}
