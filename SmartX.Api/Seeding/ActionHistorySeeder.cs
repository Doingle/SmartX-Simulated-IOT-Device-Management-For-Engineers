namespace SmartX.Api.Seeding;

using Microsoft.EntityFrameworkCore;
using SmartX.Api.Data;
using SmartX.Api.Data.Entities;
using SmartX.Api.Services;
using SmartX.Core.Enums;

/// <summary>
/// seeds historical operator action and alert observation sessions when the database is first initialized
/// </summary>
public static class ActionHistorySeeder
{
    #region Methods

    //------------------------------
    // this method writes a week of typical operator sessions when the action log is empty
    // returns the number of events written
    public static async Task<int> SeedIfEmptyAsync(SmartXDbContext dbContext, CancellationToken ct = default)
    {

        // this if statement skips seeding when action events already exist in the database
        if (await dbContext.ActionEvents.AnyAsync(ct))
        {
            return 0;
        }

        List<ActionEventEntity> events = new List<ActionEventEntity>(60);
        DateTime baseTime = DateTime.UtcNow.AddDays(-7);
        int sessionIndex = 0;

        int aCount = 0;
        int bCount = 0;
        int cCount = 0;
        int dCount = 0;

        // this loop interleaves sessions A, B, C, D, A, B, ... across a week so the timeline looks natural
        while (aCount < 6 || bCount < 5 || cCount < 4 || dCount < 3)
        {
            if (aCount < 6)
            {
                DateTime sessionStart = baseTime.AddHours(sessionIndex * 6);
                AddEvent(events, sessionStart.AddSeconds(0), ActionEventKind.Alert, ActionTokens.Alert("AA:BB:CC:00:00:01", AlertKind.Anomaly), "Ambient Temp - Pack Station 3 out of range", "AA:BB:CC:00:00:01");
                AddEvent(events, sessionStart.AddSeconds(40), ActionEventKind.Search, ActionTokens.SearchDevice("AA:BB:CC:00:00:01"), "Searched for Ambient Temp - Pack Station 3", "AA:BB:CC:00:00:01");
                AddEvent(events, sessionStart.AddSeconds(75), ActionEventKind.Command, ActionTokens.Command("AA:BB:CC:00:00:0C", 1), "Set Cooling Fan - Pack Station 3 to on", "AA:BB:CC:00:00:0C");
                if (aCount == 1 || aCount == 4)
                {
                    AddEvent(events, sessionStart.AddSeconds(110), ActionEventKind.Search, ActionTokens.SearchDevice("AA:BB:CC:00:00:09"), "Searched for Packing Speed - Pack Station 3", "AA:BB:CC:00:00:09");
                }

                aCount++;
                sessionIndex++;
            }

            if (bCount < 5)
            {
                DateTime sessionStart = baseTime.AddHours(sessionIndex * 6);
                AddEvent(events, sessionStart.AddSeconds(0), ActionEventKind.Alert, ActionTokens.Alert("AA:BB:CC:00:00:05", AlertKind.Anomaly), "Conveyor Motor Power - Segment B out of range", "AA:BB:CC:00:00:05");
                AddEvent(events, sessionStart.AddSeconds(30), ActionEventKind.Search, ActionTokens.SearchDevice("AA:BB:CC:00:00:07"), "Searched for Gate Valve - Segment B", "AA:BB:CC:00:00:07");
                AddEvent(events, sessionStart.AddSeconds(60), ActionEventKind.Command, ActionTokens.Command("AA:BB:CC:00:00:07", 0), "Set Gate Valve - Segment B to closed", "AA:BB:CC:00:00:07");
                if (bCount < 4)
                {
                    AddEvent(events, sessionStart.AddSeconds(65), ActionEventKind.Command, ActionTokens.Command("AA:BB:CC:00:00:0D", 0), "Set Conveyor Relay - Segment B to off", "AA:BB:CC:00:00:0D");
                }

                bCount++;
                sessionIndex++;
            }

            if (cCount < 4)
            {
                DateTime sessionStart = baseTime.AddHours(sessionIndex * 6);
                AddEvent(events, sessionStart.AddSeconds(0), ActionEventKind.Alert, ActionTokens.Alert("AA:BB:CC:00:00:07", AlertKind.Disconnected), "Gate Valve - Segment B disconnected", "AA:BB:CC:00:00:07");
                AddEvent(events, sessionStart.AddSeconds(50), ActionEventKind.Search, ActionTokens.SearchText("conveyor segment b"), "Searched for \"conveyor segment b\"", null);
                AddEvent(events, sessionStart.AddSeconds(90), ActionEventKind.Search, ActionTokens.SearchDevice("AA:BB:CC:00:00:08"), "Searched for Sorting Arm - Segment A", "AA:BB:CC:00:00:08");
                cCount++;
                sessionIndex++;
            }

            if (dCount < 3)
            {
                DateTime sessionStart = baseTime.AddHours(sessionIndex * 6);
                AddEvent(events, sessionStart.AddSeconds(0), ActionEventKind.Alert, ActionTokens.Alert("AA:BB:CC:00:00:0B", AlertKind.Anomaly), "Fulfillment Success - Dispatch Lane 1 out of range", "AA:BB:CC:00:00:0B");
                AddEvent(events, sessionStart.AddSeconds(45), ActionEventKind.Search, ActionTokens.SearchDevice("AA:BB:CC:00:00:09"), "Searched for Packing Speed - Pack Station 3", "AA:BB:CC:00:00:09");
                dCount++;
                sessionIndex++;
            }
        }

        await dbContext.ActionEvents.AddRangeAsync(events, ct);
        await dbContext.SaveChangesAsync(ct);
        return events.Count;

    }

    #endregion

    #region Helpers

    //------------------------------
    // this helper method constructs and appends an action event entity to the list
    private static void AddEvent(
        List<ActionEventEntity> list,
        DateTime at,
        ActionEventKind kind,
        string token,
        string label,
        string? mac)
    {

        list.Add(new ActionEventEntity
        {
            OccurredUtc = at,
            Kind = kind,
            Token = token,
            Label = label,
            MacAddress = mac
        });

    }

    #endregion
}
//------------------------------EOF------------------------------\\
