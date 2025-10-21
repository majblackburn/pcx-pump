using Microsoft.Xrm.Sdk;

namespace DHS.BOOST.SetName
{
    internal class DummyLogger : ITracingService
    {
        public void Trace(string format, params object[] args)
        {
        }
    }
}