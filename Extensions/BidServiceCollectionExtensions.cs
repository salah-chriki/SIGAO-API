using Microsoft.Extensions.DependencyInjection;
using sigao.api.Core.BusinessLogic;
using sigao.api.Core.Interfaces;
using sigao.api.Services;

namespace sigao.api.Extensions
{
    public static class BidServiceCollectionExtensions
    {
        public static IServiceCollection AddBidServices(this IServiceCollection services)
        {
            services.AddScoped<IBidManager, BidManager>();
            services.AddScoped<IBidService, BidService>();
            
            return services;
        }
    }
}
