
var builder = WebApplication.CreateBuilder(args);

// Add Aspire Service Defaults
builder.AddServiceDefaults();

// Add services to the container.
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

var app = builder.Build();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();

// Map Aspire default endpoints
app.MapDefaultEndpoints();

app.Run();
