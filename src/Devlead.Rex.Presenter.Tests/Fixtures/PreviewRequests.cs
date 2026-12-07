namespace Devlead.Rex.Presenter.Tests.Fixtures;

public static class PreviewRequests
{
    /// <summary>A request as one line, for snapshots.</summary>
    public static string Describe(PreviewRequest request)
        => request switch
        {
            PreviewRequest.Show { Source: var source, Focus: var focus } => $"focus source={source ?? "-"} focus={focus ?? "-"}",
            PreviewRequest.Reset => "reset",
        };
}
