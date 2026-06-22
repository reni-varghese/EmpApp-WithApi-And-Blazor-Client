using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.JSInterop;
using System.Security.Claims;
using System.Text.Json;

namespace EmployeeApp.UI.Auth
{
    public class CustomAuthenticationStateProvider : AuthenticationStateProvider
    {
        private ClaimsPrincipal _currentUser=new ClaimsPrincipal(new ClaimsIdentity());

        private readonly IJSRuntime _js;

        public CustomAuthenticationStateProvider(IJSRuntime js)
        {
            _js = js;
        }

        public async override Task<AuthenticationState> GetAuthenticationStateAsync()
        {
            if (_currentUser.Identity!.IsAuthenticated)
            {
                return new AuthenticationState(_currentUser);
            }

            var token = await _js.InvokeAsync<string>("localStorage.getItem", "token");
            if (string.IsNullOrEmpty(token))
            {
                return new AuthenticationState(new ClaimsPrincipal(new ClaimsIdentity()));
            }

            var claims = ParseClaimsFromJwt(token);
            var identity = new ClaimsIdentity(claims, "jwt");
            _currentUser=new ClaimsPrincipal(identity);
            return new AuthenticationState(_currentUser);





        }

        private IEnumerable<Claim> ParseClaimsFromJwt(string jwt)
        {

            var claims=new List<Claim>();
            var payload = jwt.Split(".")[1];

            switch(payload.Length % 4)
            {
                case 2: payload += "==";break;
                case 3: payload += "=";break;
            }

            var jsonBytes=Convert.FromBase64String(payload);

            var keyValuePairs = JsonSerializer.Deserialize<Dictionary<string, JsonElement>>(jsonBytes);
            if (keyValuePairs == null) return claims;
            foreach(var kvp in keyValuePairs)
            {
                if(kvp.Value.ValueKind == JsonValueKind.Array)
                {
                    foreach(var element in kvp.Value.EnumerateArray())
                    {
                        claims.Add(new Claim(kvp.Key, element.ToString()));
                    }

                }
                claims.Add(new Claim(kvp.Key, kvp.Value.ToString()));
            }

            return claims;


        }

        public void NotifyUserLoggedIn(string token)
        {
            var claims=ParseClaimsFromJwt(token);
            var identity = new ClaimsIdentity(claims, "jwt");
            _currentUser = new ClaimsPrincipal(identity);
            NotifyAuthenticationStateChanged(Task.FromResult(new AuthenticationState(_currentUser)));
        }

        public void NotifyUserLoggedOut()
        {
            _currentUser = new ClaimsPrincipal(new ClaimsIdentity());

            NotifyAuthenticationStateChanged(Task.FromResult(new AuthenticationState(_currentUser)));
        }
    }
}
