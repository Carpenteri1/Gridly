using Gridly.Entities;
using Gridly.Models;

namespace Gridly.Factories
{
    public static class IconFactory
    {
        public static IconEntity Create(IconModel? icon)
       => new IconEntity()
       {
           Name = icon?.Name ?? string.Empty,
           Type = icon?.Type ?? string.Empty,
           Base64Data = icon?.Base64Data ?? string.Empty,
           MaterialIcon = icon?.MaterialIcon ?? "box"
       };
    }
}
