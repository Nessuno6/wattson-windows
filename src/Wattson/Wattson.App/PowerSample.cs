using System;

namespace Wattson.App;

internal readonly record struct PowerSample(DateTime At, double Watts, bool FromBattery);
