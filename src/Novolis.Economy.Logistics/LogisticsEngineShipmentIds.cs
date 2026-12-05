using Novolis.Economy;
using Novolis.Economy.Production;

namespace Novolis.Economy.Logistics;

internal static class LogisticsEngineShipmentIds
{
  public static Guid Create(FirmId firmId, SimulationHour now, ProductId productId, Quantity qty)
  {
    var bytes = firmId.Value.ToByteArray();
    var hour = BitConverter.GetBytes(now.HourIndex);
    Buffer.BlockCopy(hour, 0, bytes, 8, 4);
    bytes[12] = (byte)StableIdentityHash.Guid(productId.Value);
    bytes[13] = (byte)qty.Value;
    bytes[14] = 0x51;
    bytes[15] = 0x1F;
    return new Guid(bytes);
  }
}