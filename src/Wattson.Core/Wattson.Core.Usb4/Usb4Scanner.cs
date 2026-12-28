using System;
using System.Collections.Generic;
using System.Linq;
using Wattson.Core.Native;
using Wattson.Core.Usb;

namespace Wattson.Core.Usb4;

public static class Usb4Scanner
{
	public static Usb4Scan Scan(List<UsbController> controllers, Usb4Rundown? rundown = null)
	{
		List<Usb4Router> list = new List<Usb4Router>();
		foreach (string item in PnpNode.InstanceIds("PCI"))
		{
			PnpNode pnpNode = PnpNode.FromInstanceId(item);
			if (pnpNode == null)
			{
				continue;
			}
			RouterKind? routerKind = HostKind(pnpNode);
			if (!routerKind.HasValue)
			{
				continue;
			}
			Usb4Router usb4Router = MakeRouter(pnpNode, routerKind.Value);
			foreach (PnpNode child in pnpNode.Children)
			{
				AddDescendants(usb4Router, child, 0);
			}
			Associate(usb4Router, controllers);
			list.Add(usb4Router);
		}
		Usb4Scan usb4Scan = new Usb4Scan
		{
			Roots = list,
			Rundown = rundown
		};
		if (rundown != null)
		{
			Apply(usb4Scan, rundown);
		}
		return usb4Scan;
	}

	private static RouterKind? HostKind(PnpNode node)
	{
		if ((node.Service ?? "").Equals("Usb4HostRouter", StringComparison.OrdinalIgnoreCase))
		{
			return RouterKind.HostRouter;
		}
		List<string> compatibleIds = node.CompatibleIds;
		if (compatibleIds.Any((string c) => c.Contains("CC_0C0340", StringComparison.OrdinalIgnoreCase)))
		{
			return RouterKind.HostRouter;
		}
		if ((node.FriendlyName ?? "").Contains("Thunderbolt", StringComparison.OrdinalIgnoreCase) && compatibleIds.Any((string c) => c.Contains("CC_0880", StringComparison.OrdinalIgnoreCase)))
		{
			return RouterKind.ThunderboltController;
		}
		return null;
	}

	private static Usb4Router MakeRouter(PnpNode node, RouterKind kind)
	{
		return new Usb4Router
		{
			InstanceId = node.InstanceId,
			Name = (node.FriendlyName ?? kind.ToString()),
			ModelName = node.BusReportedName,
			Manufacturer = node.Manufacturer,
			Kind = kind,
			Service = node.Service,
			ProblemCode = node.ProblemCode,
			HardwareIds = node.HardwareIds,
			Node = node
		};
	}

	private static void AddDescendants(Usb4Router parent, PnpNode node, int depth)
	{
		if (depth > 8)
		{
			return;
		}
		if (node.InstanceId.Contains("ROOT_DEVICE_ROUTER", StringComparison.OrdinalIgnoreCase))
		{
			Usb4Router usb4Router = parent;
			if (usb4Router.RootRouterInstanceId == null)
			{
				string text = (usb4Router.RootRouterInstanceId = node.InstanceId);
			}
			uint? problemCode = node.ProblemCode;
			if (problemCode.HasValue)
			{
				uint valueOrDefault = problemCode.GetValueOrDefault();
				usb4Router = parent;
				problemCode = usb4Router.RootRouterProblem;
				uint valueOrDefault2 = problemCode.GetValueOrDefault();
				if (!problemCode.HasValue)
				{
					valueOrDefault2 = valueOrDefault;
					Usb4Router usb4Router2 = usb4Router;
					uint? rootRouterProblem = valueOrDefault2;
					usb4Router2.RootRouterProblem = rootRouterProblem;
				}
			}
			{
				foreach (PnpNode child in node.Children)
				{
					AddDescendants(parent, child, depth + 1);
				}
				return;
			}
		}
		bool num = (node.Service ?? "").Equals("Usb4DeviceRouter", StringComparison.OrdinalIgnoreCase) || node.InstanceId.StartsWith("USB4", StringComparison.OrdinalIgnoreCase);
		Usb4Router usb4Router3 = parent;
		if (num)
		{
			usb4Router3 = MakeRouter(node, RouterKind.DeviceRouter);
			parent.Children.Add(usb4Router3);
		}
		foreach (PnpNode child2 in node.Children)
		{
			AddDescendants(usb4Router3, child2, depth + 1);
		}
	}

	private static void Associate(Usb4Router router, List<UsbController> controllers)
	{
		PnpNode node = router.Node;
		if (node == null)
		{
			return;
		}
		(uint, uint, uint)? pciAddress = node.PciAddress;
		PnpNode pnpNode = node.Parent?.Parent;
		bool flag = pnpNode?.InstanceId.StartsWith("PCI\\", StringComparison.OrdinalIgnoreCase) ?? false;
		foreach (UsbController controller in controllers)
		{
			PnpNode node2 = controller.Node;
			if (node2 == null)
			{
				continue;
			}
			bool flag2 = false;
			if (pciAddress.HasValue)
			{
				(uint, uint, uint) valueOrDefault = pciAddress.GetValueOrDefault();
				(uint, uint, uint)? pciAddress2 = node2.PciAddress;
				if (pciAddress2.HasValue)
				{
					(uint, uint, uint) valueOrDefault2 = pciAddress2.GetValueOrDefault();
					if (valueOrDefault.Item1 == valueOrDefault2.Item1 && valueOrDefault.Item2 == valueOrDefault2.Item2 && valueOrDefault.Item3 != valueOrDefault2.Item3)
					{
						flag2 = true;
						goto IL_00fa;
					}
				}
			}
			if (flag && node2.Parent?.Parent?.InstanceId == pnpNode.InstanceId)
			{
				flag2 = true;
			}
			goto IL_00fa;
			IL_00fa:
			if (flag2)
			{
				controller.Usb4HostRouter = router.DisplayName;
				router.Controllers.Add(controller.Name);
			}
		}
		if (!flag || router.Controllers.Count <= 0)
		{
			return;
		}
		foreach (PnpNode node3 in pnpNode.Descendants(6))
		{
			if (!(node3.InstanceId == node.InstanceId) && !controllers.Any((UsbController c) => c.InstanceId == node3.InstanceId) && node3.InstanceId.StartsWith("PCI\\", StringComparison.OrdinalIgnoreCase))
			{
				string text = node3.ClassName ?? "";
				if ((!text.Equals("System", StringComparison.OrdinalIgnoreCase) || !(node3.FriendlyName ?? "").Contains("PCI", StringComparison.OrdinalIgnoreCase)) && !text.Equals("USB", StringComparison.OrdinalIgnoreCase))
				{
					router.PcieEndpoints.Add(node3.FriendlyName ?? node3.InstanceId);
				}
			}
		}
	}

	public static void Apply(Usb4Scan scan, Usb4Rundown rundown)
	{
		scan.Rundown = rundown;
		foreach (Usb4Router router in scan.All)
		{
			Usb4Rundown.RundownRouter rundownRouter = rundown.Routers.FirstOrDefault((Usb4Rundown.RundownRouter r) => string.Equals(r.InstancePath, router.InstanceId, StringComparison.OrdinalIgnoreCase) || (router.RootRouterInstanceId != null && string.Equals(r.InstancePath, router.RootRouterInstanceId, StringComparison.OrdinalIgnoreCase)));
			if (rundownRouter != null)
			{
				router.Link = rundown.Describe(rundownRouter);
			}
		}
	}
}
