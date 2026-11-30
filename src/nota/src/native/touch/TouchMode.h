#ifndef TOUCH_MODE_H
#define TOUCH_MODE_H
#include <IOKit/hid/IOHIDLib.h>
int tuc_set_device_mode(IOHIDDeviceRef device, int mode, int *previous);
#endif
