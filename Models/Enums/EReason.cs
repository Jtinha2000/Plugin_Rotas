using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace BlimpPlugin.Models.Enums
{
    public enum EReason : int
    {
        None = -1,
        Disconnected,
        PlayerDeath,
        VehicleDestroyed,
        RouteDeleted,
        ExitedVehicle,
        ChangedSeat,
        UnloadedPlugin,
        CompletedRoute,
    }
}
