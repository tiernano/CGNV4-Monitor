# CGNV4 Monitor

## What is it?
Quick and dirty .NET core app to read data from the [Hitron CGNV4](https://www.hitrontech.com/product/cgnv4/) cable modem offered by [Virgin Media](https://www.virginmedia.ie/) in Ireland (and other countries) for business (and possibly other) customers. 

## Whats it monitoring?
currenty it gets the upstream and downstream channels and their information, but depending on the region and config, you may get more. check the code in program.cs.

## whats it do with the info?
Current we throw it at [InfluxDB](https://www.influxdata.com/). i then use [Grafana](https://grafana.com/) for graphing it...

## what about Docker support
yea, its there. working on building an image, but you can build it manually by running `docker build .` in the folder...

## how do i set the modem login?
set `CGNV4_USERNAME` and `CGNV4_PASSWORD`. both default to `admin`, the factory login. with Docker, put them in a file called `.env`:

```
CGNV4_USERNAME=admin
CGNV4_PASSWORD=your-password
```

then run `docker run --env-file .env <image>`. keep that file out of git.

## how do i build this?
[VS2026 or newer](https://visualstudio.microsoft.com/) (older versions cannot build for .NET 10), [.NET 10 SDK](https://dotnet.microsoft.com/), [Docker for Windows, Docker for Mac](https://www.docker.com/), [Visual Studio Code](https://code.visualstudio.com/), Linux command line.. all possible... i originally built on Windows with either VS 2019 or VS code. 


## Whats next?
No idea. what do you want?! possibly looking into [Prometheus](https://prometheus.io/) support (seperate app). no idea though.

## License?
[MIT](LICENSE.md)