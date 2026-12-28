namespace Wattson.Core.Usb;

public sealed record UsbInterfaceInfo(int Number, int Alternate, int Class, int SubClass, int Protocol);
