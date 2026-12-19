using Microsoft.JSInterop;

namespace Turmerik.Utility.BlazorServerApp.Services
{
    /// <summary>
    /// Keyboard shortcuts that are active in the whole browser viewport, wherever the focus is,
    /// from <see cref="RegisterAsync"/> until <see cref="DisposeAsync"/>. A component registers
    /// them after its first render and disposes this along with itself.
    /// Detection is done by registerShortcuts in wwwroot/js/app.js, which describes the format.
    /// </summary>
    public sealed class ShortcutRegistration : IAsyncDisposable
    {
        // Registrations are identified by id, not by element: by the time a component is
        // disposed its elements are gone from the page and can't be looked up anymore.
        private readonly string id = Guid.NewGuid().ToString("N");

        private readonly IJSRuntime js;
        private readonly Func<string, Task> handler;
        private readonly DotNetObjectReference<ShortcutRegistration> dotNetRef;

        /// <param name="js">The component's JS runtime.</param>
        /// <param name="handler">Called with the pressed combination, e.g. "Ctrl+Alt+KeyT".</param>
        public ShortcutRegistration(IJSRuntime js, Func<string, Task> handler)
        {
            this.js = js ?? throw new ArgumentNullException(nameof(js));
            this.handler = handler ?? throw new ArgumentNullException(nameof(handler));
            dotNetRef = DotNetObjectReference.Create(this);
        }

        public ValueTask RegisterAsync(object shortcuts) => js.InvokeVoidAsync(
            "AppInterop.registerShortcuts", id, dotNetRef, shortcuts);

        [JSInvokable]
        public Task HandleShortcut(string keys) => handler(keys);

        public async ValueTask DisposeAsync()
        {
            try
            {
                await js.InvokeVoidAsync("AppInterop.unregisterShortcuts", id);
            }
            catch (JSDisconnectedException)
            {
                // Page closed/reloaded: the JS registration went away with it.
            }

            dotNetRef.Dispose();
        }
    }
}
