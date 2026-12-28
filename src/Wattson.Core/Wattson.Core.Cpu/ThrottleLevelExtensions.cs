namespace Wattson.Core.Cpu;

public static class ThrottleLevelExtensions
{
	public static string Label(this ThrottleLevel level)
	{
		return level switch
		{
			ThrottleLevel.None => "No", 
			ThrottleLevel.Slight => "Slightly", 
			ThrottleLevel.Moderate => "Yes", 
			_ => "A lot", 
		};
	}
}
