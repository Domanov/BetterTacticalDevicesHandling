using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json.Nodes;
using System.Threading.Tasks;
using SPTushonka.Common.Http;
using BetterTacticalDevicesHandling.Client.Devices;
using static BetterTacticalDevicesHandling.Client.Inspect.Constants.LightStateStore;

namespace BetterTacticalDevicesHandling.Client.Inspect;

// Out of raid the game has no inventory action for device state, so changes go to the mod's server route.
internal static class LightStateStore
{
    // Returns the ids the server did not save; all ids when the request itself failed.
    public static async Task<HashSet<string>> Save(IReadOnlyList<DeviceState> states)
    {
        JsonObject request = new JsonObject
        {
            [JsonItems] = new JsonArray(states.Select(s => (JsonNode)new JsonObject
            {
                [JsonId] = s.Id,
                [JsonIsActive] = s.IsActive,
                [JsonMode] = s.Mode
            }).ToArray())
        };
        try
        {
            string response = await RequestHandler.PostJsonAsync(RouteLights, request.ToJsonString());
            JsonArray failed = JsonNode.Parse(response)[JsonFailed] as JsonArray;
            return new HashSet<string>(failed?.Select(t => (string)t) ?? Enumerable.Empty<string>());
        }
        catch (Exception e)
        {
            Plugin.Log.LogError($"Inspect: saving light state failed (is the server part of {Plugin.Name} installed?): {e.Message}");
            return new HashSet<string>(states.Select(s => s.Id));
        }
    }
}
