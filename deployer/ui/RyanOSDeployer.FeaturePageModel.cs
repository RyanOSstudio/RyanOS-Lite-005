using System.Collections.Generic;

namespace RyanOSDeployer;

public class FeaturePageModel
{
	public bool IsRadio;

	public string Description = "";

	public string TopLine = "";

	public string DependsOn;

	public string DefaultOption;

	public bool IsRequired;

	public List<OptionModel> Options = new List<OptionModel>();
}
