var builder = WebApplication.CreateBuilder(args);

builder.WebHost.ConfigureKestrel(options =>
{
    options.ListenLocalhost(5294);
});

var app = builder.Build();

app.Use(
    async (context, next) =>
    {
        if (context.Request.Query["secure"] != "true")
        {
            context.Response.StatusCode = 400;
            await context.Response.WriteAsync("Simulated HTTPS required");
        }
        await next();
    }
);

app.Use(
    async (context, next) =>
    {
        var input = context.Request.Query["input"];
        if (!IsValidInput(input))
        {
            context.Response.StatusCode = 400;
            await context.Response.WriteAsync("Invalid input");
        }
        await next();
    }
);

app.Use(
    async (context, next) =>
    {
        if (context.Request.Path == "/unauthorized")
        {
            context.Response.StatusCode = 401;
            await context.Response.WriteAsync("Unauthorized Access");
        }
        await next();
    }
);

app.Use(
    async (context, next) =>
    {
        if (context.Request.Query["authenticated"] != "true")
        {
            context.Response.StatusCode = 403;
            await context.Response.WriteAsync("Access denied");
            return;
        }

        context.Response.Cookies.Append(
            "SecureCookie",
            "SecureData",
            new CookieOptions { HttpOnly = true, Secure = true }
        );

        await next();
    }
);

app.Use(
    async (context, next) =>
    {
        await next(); // Run the next middleware first

        if (context.Response.StatusCode >= 400)
        {
            Console.WriteLine(
                $"Security Event: {context.Request.Path} - Status Code: {context.Response.StatusCode}"
            );
        }
    }
);

app.Use(
    async (context, next) =>
    {
        await Task.Delay(300);
        Console.WriteLine("Task performed async");
        await next();
    }
);

app.Run();

app.MapGet(
    "/",
    () =>
    {
        Console.WriteLine("Hello world");
    }
);

static bool IsValidInput(string input)
{
    return string.IsNullOrEmpty(input)
        || (input.All(char.IsLetterOrDigit) && !input.Contains("<script>"));
}
