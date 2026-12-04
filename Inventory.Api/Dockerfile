# This Dockerfile builds the API in one stage, then copies only the published app into a separate, smaller runtime stage. 
# That’s called a multi-stage build: the .NET SDK is needed to compile the app, but the running container only needs the ASP.NET 
# Core runtime and published files. 

# Build stage
#Starts a stage named build, based on Microsoft’s .NET 10 SDK image. It includes tools for restoring packages and compiling the application.
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build

WORKDIR /src

# Copies the project file(s) into /src, then downloads/restores the project’s NuGet dependencies. 
# Copying the project file before the rest of the code can help Docker reuse this restore step from its build cache when only
# source files change. If the project relies on other files for dependency configuration—such as a solution file or Directory.
# Packages.props—those may also need to be copied before dotnet restore.
COPY *.csproj ./
RUN dotnet restore

COPY . .
RUN dotnet publish -c Release -o /app/publish

# Runtime stage
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final

WORKDIR /app

#The SDK image, source code, and build intermediates aren’t copied over.
COPY --from=build /app/publish .

#This doesn’t publish the port to your computer by itself. When running the container, you typically map a host port to it, 
# for example with -p 8080:8080. The application also needs to be configured to listen on that container port.
EXPOSE 8080

#Sets the command Docker runs when the container starts: launch the .NET runtime and run Inventory.Api.dll.
ENTRYPOINT ["dotnet", "Inventory.Api.dll"]