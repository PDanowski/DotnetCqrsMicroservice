using System.Diagnostics.CodeAnalysis;

namespace DeviceService.Core.Models
{
    public record Device
    {
        public required DeviceId Id { get; init; }

        /// <summary>
        /// DeviceProfile assigned to the device.
        /// </summary>
        /// <returns></returns>
        public required DeviceProfile DeviceProfile { get; init; }

        public required string MonitoringProfileCode { get; set; }

        public required MonitoringProfile MonitoringProfile { get; set; }

        /// <summary>
        /// Device Name
        /// </summary>
        public required string Name { get; set; }

        /// <summary>
        /// Optional Device description
        /// </summary>
        public string? Description { get; set; }

        [SetsRequiredMembers]
        public Device(
            DeviceId id,
            DeviceProfile deviceProfile,
            MonitoringProfile monitoringProfile,
            string name,
            string? description)
        {
            Id = id;
            DeviceProfile = deviceProfile;
            MonitoringProfile = monitoringProfile;
            MonitoringProfileCode = monitoringProfile.Code;
            Name = name;
            Description = description;
        }

        private Device() { }
    }
}
