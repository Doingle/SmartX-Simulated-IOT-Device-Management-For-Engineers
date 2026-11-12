namespace SmartX.Interface.Services;

using Microsoft.AspNetCore.SignalR.Client;
using SmartX.Interface.Configuration;
using SmartX.Interface.Contracts;

/// <summary>
/// keeps a signalr connection to the gateway open and raises its pushed events on the ui thread
/// </summary>
public class LiveUpdatesClient : IAsyncDisposable
{
    #region Fields

    private readonly HubConnection Connection;
    // captured on the ui thread so every event handler can touch controls safely
    private readonly SynchronizationContext? UiContext;
    private readonly CancellationTokenSource Lifetime = new CancellationTokenSource();

    #endregion

    #region Properties

    public LiveConnectionState State { get; private set; } = LiveConnectionState.Disconnected;

    #endregion

    public event EventHandler<LiveAlertDto>? AlertChanged;
    public event EventHandler<CommandsChangedDto>? CommandsChanged;
    public event EventHandler<InsightsResponseDto>? SuggestionsChanged;
    public event EventHandler<TopologyChangedDto>? TopologyChanged;
    public event EventHandler<LiveConnectionState>? StateChanged;

    #region Constructors

    // initialises the hub connection, its automatic reconnect delays and the pushed message handlers
    public LiveUpdatesClient()
    {
        this.UiContext = SynchronizationContext.Current;
        this.Connection = new HubConnectionBuilder()
            .WithUrl(ApiSettings.BaseUrl + ApiSettings.LiveHubPath)
            .WithAutomaticReconnect(new[] { TimeSpan.Zero, TimeSpan.FromSeconds(2), TimeSpan.FromSeconds(5), TimeSpan.FromSeconds(10), TimeSpan.FromSeconds(30) })
            .Build();

        this.Connection.On<LiveAlertDto>("AlertChanged", dto => this.Raise(this.AlertChanged, dto));
        this.Connection.On<CommandsChangedDto>("CommandsChanged", dto => this.Raise(this.CommandsChanged, dto));
        this.Connection.On<InsightsResponseDto>("SuggestionsChanged", dto => this.Raise(this.SuggestionsChanged, dto));
        this.Connection.On<TopologyChangedDto>("TopologyChanged", dto => this.Raise(this.TopologyChanged, dto));

        this.Connection.Reconnecting += error =>
        {
            this.SetState(LiveConnectionState.Reconnecting);
            return Task.CompletedTask;
        };
        this.Connection.Reconnected += connectionId =>
        {
            this.SetState(LiveConnectionState.Connected);
            return Task.CompletedTask;
        };
        this.Connection.Closed += async error =>
        {
            this.SetState(LiveConnectionState.Disconnected);

            // this if statement starts the slow retry loop again once automatic reconnect has given up
            if (!this.Lifetime.IsCancellationRequested)
            {
                await this.StartAsync();
            }
        };
    }

    #endregion

    #region Methods

    //------------------------------
    // this method connects to the hub and keeps retrying every five seconds while the api is still starting
    // returns a task that completes once connected or the client is disposed
    public async Task StartAsync()
    {

        while (!this.Lifetime.IsCancellationRequested)
        {
            try
            {
                this.SetState(LiveConnectionState.Connecting);
                await this.Connection.StartAsync(this.Lifetime.Token);
                this.SetState(LiveConnectionState.Connected);
                return;
            }
            catch (OperationCanceledException)
            {
                return;
            }
            // this catch waits and tries again because the api may still be seeding its database
            catch (Exception)
            {
                this.SetState(LiveConnectionState.Disconnected);
                try
                {
                    await Task.Delay(5000, this.Lifetime.Token);
                }
                catch (OperationCanceledException)
                {
                    return;
                }
            }
        }

    }

    //------------------------------
    // this method stops the retry loop and closes the connection
    // returns a task that completes when the connection is disposed
    public async ValueTask DisposeAsync()
    {

        this.Lifetime.Cancel();
        await this.Connection.DisposeAsync();
        this.Lifetime.Dispose();

    }

    #endregion

    #region Helpers

    //------------------------------
    // this helper method raises an event on the ui thread when one was captured
    private void Raise<T>(EventHandler<T>? handler, T payload)
    {

        if (handler == null)
        {
            return;
        }

        if (this.UiContext != null)
        {
            this.UiContext.Post(_ => handler(this, payload), null);
        }
        else
        {
            handler(this, payload);
        }

    }

    //------------------------------
    // this helper method records the connection state and tells listeners
    private void SetState(LiveConnectionState state)
    {

        this.State = state;
        this.Raise(this.StateChanged, state);

    }

    #endregion
}
//------------------------------EOF------------------------------\\

