using StackExchange.Redis;
using System;
using System.Collections.Generic;
using System.Text;

namespace Medora.Api.Tests.Infrastrucutre
{
    internal static class NoOpRedis
    {
        public static IConnectionMultiplexer Instance { get; } = new NoOpConnectionMultiplexer();
    }
}
