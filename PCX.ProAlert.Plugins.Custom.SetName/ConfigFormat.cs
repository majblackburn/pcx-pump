using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.Json.Serialization;
using System.Threading.Tasks;

namespace DHS.BOOST.SetName
{
    internal class ConfigFormat
    {
        [JsonPropertyName("targetFieldName")]
        public string TargetFieldName { get; set; }

        [JsonPropertyName("separator")]
        public string Separator { get; set; }

        [JsonPropertyName("format")]
        public string Format { get; set; }

        [JsonPropertyName("overrideIfSet")]
        public bool OverrideIfSet { get; set; }
    }
}