using MHServerEmu.Core.Network.Web;
using MHServerEmu.WebFrontend.ConfigEditor;
using MHServerEmu.WebFrontend.Models;

namespace MHServerEmu.WebFrontend.Handlers.WebApi
{
    public class ConfigEditorWebHandler : WebHandler
    {
        protected override async Task Get(WebRequestContext context)
        {
            await context.SendJsonAsync(ConfigEditorService.GetEditorState());
        }

        protected override async Task Post(WebRequestContext context)
        {
            ConfigEditorSaveRequest request = await context.ReadJsonAsync<ConfigEditorSaveRequest>();
            ConfigEditorSaveResponse response = ConfigEditorService.SaveOverrides(request);

            if (response.Success == false)
                context.StatusCode = 400;

            await context.SendJsonAsync(response);
        }
    }
}
