namespace Strata.Contracts;

public enum Earthwork { Brush, Regenerate, RequireDrain, InitialLimit, Extract, MaintainMinimum }
public sealed record ValleyEdit(Earthwork Kind, int Cell, int Value, int Radius = 0);
public sealed record ValleyPlan(int Anchor, ValleyEdit[] Edits);
public sealed record CatchmentBalance(int Outlet, int Cells, long Inflow, long Runoff, long StorageChange, long Outflow);
public sealed record ValleyResult(Survey Land, CatchmentBalance[] Balances, int[] OutletByCell);
