using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.Unicode;
using System.Threading.Tasks;

namespace Master.Configuration.Json
{
    public class JsonConfigurationStoreOption
    {
        [JsonIgnore]
        public JsonSerializerOptions JsonOptions { get; init; } = new JsonSerializerOptions()
        {

            // 是否允许 JSON 中的尾随逗号
            AllowTrailingCommas = true,
            // 是否格式化输出的 JSON，使其更具可读性
            WriteIndented = true,
            // 忽略默认值的属性或字段
            DefaultIgnoreCondition = JsonIgnoreCondition.Never,
            // 是否包含字段（不仅仅是属性）
            IncludeFields = true,
            // 设置编码器，支持所有 Unicode 范围
            Encoder = JavaScriptEncoder.Create(new TextEncoderSettings(UnicodeRanges.All)),
            // 以允许命名的浮点文字
            NumberHandling = JsonNumberHandling.AllowNamedFloatingPointLiterals,
            //跳过 JSON 中的注释
            ReadCommentHandling = JsonCommentHandling.Skip,
        };

        public string BaseDirectory { get; init; } = "configs";
    }
}
