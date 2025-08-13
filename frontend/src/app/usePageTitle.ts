import { useEffect } from "react";
import { useLocation } from "react-router-dom";

export function usePageTitle(appName = "Varta") {
  const { pathname } = useLocation();
  useEffect(() => {
    const map: Record<string, string> = {
      "/": "Співробітники",
      "/employees": "Співробітники",
      "/departments": "Підрозділи",
      "/rooms": "Приміщення",
      "/access": "Доступ департаментів",
      "/events": "Події",
    };
    const key = Object.keys(map).find(k => pathname.startsWith(k)) ?? "/";
    document.title = `${appName} — ${map[key]}`;
  }, [pathname, appName]);
}
