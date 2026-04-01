# Deploy Checklist

1. Provision Ubuntu 24.04 LTS host
2. Install .NET runtime and Caddy
3. Copy publish artifacts to `/opt/mhserveremu`
4. Copy `Calligraphy.sip` and `mu_cdata.sip`
5. Configure `Config.ini` and `ConfigOverride.ini`
6. Install systemd unit
7. Install Caddy config
8. Validate:
   - `http://play.example.com/SiteConfig.xml`
   - `https://play.example.com/AuthServer/Login/IndexPB`
   - `http://127.0.0.1:8080/Dashboard/`
9. Enable backup jobs
10. Enable monitoring
