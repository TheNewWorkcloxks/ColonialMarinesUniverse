using Content.Shared.CMU14.SelfDestruct;
using Robust.Client.UserInterface;
using Robust.Client.UserInterface.Controls;
using Robust.Client.UserInterface.CustomControls;

namespace Content.Client.CMU14.SelfDestruct;

public sealed class CMUSelfDestructBui(EntityUid owner, Enum uiKey) : BoundUserInterface(owner, uiKey)
{
    private Label? _status;
    private Button? _start;

    protected override void Open()
    {
        base.Open();
        var window = this.CreateWindow<DefaultWindow>();
        window.Title = Loc.GetString("cmu-self-destruct-ui-title");
        window.MinWidth = 560;
        var body = new BoxContainer
        {
            Orientation = BoxContainer.LayoutOrientation.Vertical,
            SeparationOverride = 10,
            Margin = new Thickness(12),
        };
        window.Contents.AddChild(body);
        body.AddChild(new Label { Text = Loc.GetString("cmu-self-destruct-ui-warning") });
        body.AddChild(new Label { Text = Loc.GetString("cmu-self-destruct-ui-timing") });
        _status = new Label();
        body.AddChild(_status);
        _start = new Button { Text = Loc.GetString("cmu-self-destruct-start"), Disabled = true };
        _start.OnPressed += _ => SendMessage(new CMUSelfDestructStartMessage());
        body.AddChild(_start);
    }

    protected override void UpdateState(BoundUserInterfaceState state)
    {
        if (state is not CMUSelfDestructUiState selfDestruct || _status == null || _start == null)
            return;
        _status.Text = Loc.GetString(selfDestruct.Status switch
        {
            CMUSelfDestructStatus.CountingDown => "cmu-self-destruct-ui-counting",
            CMUSelfDestructStatus.Detonated => "cmu-self-destruct-ui-detonated",
            _ => "cmu-self-destruct-ui-ready",
        });
        _start.Disabled = selfDestruct.Status != CMUSelfDestructStatus.Ready;
    }
}
