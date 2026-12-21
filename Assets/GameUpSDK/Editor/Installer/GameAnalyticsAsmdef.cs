namespace GameUp.SDK.Installer
{
    /// <summary>
    /// Nội dung <c>GameAnalyticsSDK.asmdef</c>. GameAnalytics gọi thẳng class của MAX / LevelPlay trong code chỉ compile cho máy thật,
    /// nên thiếu tham chiếu thì Editor không báo mà build Android / iOS hỏng. Mạng chưa cài thì Unity bỏ qua tên assembly.
    /// </summary>
    public static class GameAnalyticsAsmdef
    {
        private const string EmptyReferences = "\"references\": []";
        private const string MediationReferences = "\"references\": [\"MaxSdk.Scripts\", \"Unity.LevelPlay\"]";

        public const string DefaultJson =
            "{\n" +
            "    \"name\": \"GameAnalyticsSDK\",\n" +
            "    \"rootNamespace\": \"GameAnalyticsSDK\",\n" +
            "    " + MediationReferences + ",\n" +
            "    \"includePlatforms\": [],\n" +
            "    \"excludePlatforms\": [],\n" +
            "    \"allowUnsafeCode\": false,\n" +
            "    \"overrideReferences\": false,\n" +
            "    \"precompiledReferences\": [],\n" +
            "    \"autoReferenced\": true,\n" +
            "    \"defineConstraints\": [],\n" +
            "    \"versionDefines\": [],\n" +
            "    \"noEngineReferences\": false\n" +
            "}\n";

        /// <summary>Chỉ sửa asmdef còn danh sách rỗng của bản cũ; dev đã tự khai báo tham chiếu thì giữ nguyên.</summary>
        public static string AddMediationReferences(string asmdefJson) =>
            asmdefJson.Replace(EmptyReferences, MediationReferences);
    }
}
