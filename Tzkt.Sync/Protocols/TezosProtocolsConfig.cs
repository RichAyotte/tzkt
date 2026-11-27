namespace Tzkt.Sync.Services
{
    public class TezosProtocolsConfig
    {
        public bool Validation { get; set; } = true;
        public List<string>? Precompiles { get; set; } = null;

        /// <summary>
        /// Contracts whose big_map %pages (nat bytes) is a paged owner ledger, indexed as NFTs.
        /// </summary>
        public HashSet<string> PagedLedgers { get; set; } = [];
    }

    public static class TezosProtocolsConfigExt
    {
        public static TezosProtocolsConfig GetTezosProtocolsConfig(this IConfiguration config)
        {
            return config.GetSection("Protocols")?.Get<TezosProtocolsConfig>() ?? new();
        }
    }
}
