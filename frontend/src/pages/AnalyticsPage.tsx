import { useEffect, useState } from "react";

import { AccessEventsApi } from "../entities/accessevents/api";
import { EmployeesApi } from "../entities/employees/api";
import { DepartmentsApi } from "../entities/departments/api";
import { RoomsApi } from "../entities/rooms/api";

import type { AccessEventReadDTO } from "../entities/accessevents/types";
import type { EmployeeReadDTO } from "../entities/employees/types";
import type { RoomReadDTO } from "../entities/rooms/types";

import {
  computeEarlyLeavesByDepartment,
  computeRoomVisits,
  computeDeniedAttempts,
  type EarlyLeaveByDepartmentDTO,
  type RoomVisitStatDTO,
  type EmployeeDeniedStatDTO,
} from "../entities/analytics/local";

import {
  ResponsiveContainer,
  BarChart,
  Bar,
  XAxis,
  YAxis,
  CartesianGrid,
  Tooltip,
  Legend,
} from "recharts";

const CHART_COLORS = {
  barLight:  "#9ca3af",
  barLight2: "#b1b6bf",
  barLight3: "#93a1b1",
  tick:      "#cbd5e1",
  grid:      "#4b5563",
  legend:    "#d1d5db",
};

const TOOLTIP_FONT_BASE =
  'Inter, ui-sans-serif, system-ui, -apple-system, "Segoe UI", Roboto, "Helvetica Neue", Arial';

const WHITE_TOOLTIP = {
  wrapperStyle: {
    fontFamily: TOOLTIP_FONT_BASE,
    fontSize: 14,
    lineHeight: "20px",
  } as React.CSSProperties,
  contentStyle: {
    background: "#ffffff",
    border: "1px solid rgba(0,0,0,0.15)",
    borderRadius: "var(--rounded-box, 12px)",
    boxShadow:
      "0 6px 18px rgba(0,0,0,0.35), 0 2px 6px rgba(0,0,0,0.25)",
    padding: "10px 12px",
  } as React.CSSProperties,
  labelStyle: {
    fontFamily: TOOLTIP_FONT_BASE,
    fontSize: 14,
    lineHeight: "20px",
    color: "#ffffff",
    fontWeight: 600,      
    textShadow: "0 0 2px #000, 0 0 6px #000",
    marginBottom: 6,
  } as React.CSSProperties,
  itemStyle: {
    fontFamily: TOOLTIP_FONT_BASE,
    fontSize: 14,
    lineHeight: "20px",
    color: "#ffffff",
    fontWeight: 600,      
    textShadow: "0 0 2px #000, 0 0 6px #000",
  } as React.CSSProperties,
};


const CHART_LAYOUT = {
  xTickHeight: 96,
  margin: { top: 8, right: 12, bottom: 88, left: 8 } as const,
};

function toISODate(d: Date) { return d.toISOString().slice(0, 10); }
function startOfDayISO(d: string) { return d + "T00:00:00"; }
function endOfDayISO(d: string) { return d + "T23:59:59"; }

export default function AnalyticsPage() {
  const today = new Date();
  const from = new Date(); from.setDate(today.getDate() - 30);

  const [dateFrom, setDateFrom] = useState(toISODate(from));
  const [dateTo, setDateTo] = useState(toISODate(today));
  const [workdayEnd, setWorkdayEnd] = useState("18:00");

  const [events, setEvents] = useState<AccessEventReadDTO[]>([]);
  const [employees, setEmployees] = useState<EmployeeReadDTO[]>([]);
  const [rooms, setRooms] = useState<RoomReadDTO[]>([]);

  const [early, setEarly] = useState<EarlyLeaveByDepartmentDTO[]>([]);
  const [visits, setVisits] = useState<RoomVisitStatDTO[]>([]);
  const [denied, setDenied] = useState<EmployeeDeniedStatDTO[]>([]);

  const [loading, setLoading] = useState(false);
  const [err, setErr] = useState("");

  async function loadAll() {
    setLoading(true); setErr("");
    try {
      const [emps, _deps, rms] = await Promise.all([
        EmployeesApi.list(),
        DepartmentsApi.list(),
        RoomsApi.list(),
      ]);
      setEmployees(emps);
      setRooms(rms);

      const all: AccessEventReadDTO[] = [];
      const pageSize = 500;
      let page = 1;
      const MAX_PAGES = 40;
      while (page <= MAX_PAGES) {
        const batch = await AccessEventsApi.list({
          dateFrom: startOfDayISO(dateFrom),
          dateTo: endOfDayISO(dateTo),
          page,
          pageSize,
        });
        all.push(...batch);
        if (batch.length < pageSize) break;
        page += 1;
      }
      setEvents(all);

      setEarly(computeEarlyLeavesByDepartment(all, emps, rms, workdayEnd));
      setVisits(computeRoomVisits(all, rms));
      setDenied(computeDeniedAttempts(all));
    } catch (e: any) {
      setErr(e.message || "Помилка завантаження аналітики");
    } finally {
      setLoading(false);
    }
  }

  useEffect(() => { loadAll();}, []);

  const top = <T,>(arr: T[], n = 10) => arr.slice(0, n);

  const chartEarly  = top(early, 10).map(r => ({
    name: r.departmentName ?? "(без підрозділу)",
    value: r.earlyLeaves
  }));

  const chartVisits = top(visits, 10).map(r => ({
    name: r.roomName,
    value: r.visitCount
  }));

  const chartDenied = top(denied, 10).map(r => ({
    name: r.employeeName,
    value: r.deniedCount
  }));

  return (
    <section className="max-w-7xl mx-auto">
      <div className="breadcrumbs text-sm"><ul><li>Головна</li><li>Аналітика</li></ul></div>

      <div className="mt-2 mb-4 flex flex-wrap items-end gap-3">
        <div className="form-control">
          <span className="label-text">Від дати</span>
          <input type="date" className="input input-bordered" value={dateFrom}
                 onChange={e => setDateFrom(e.target.value)} />
        </div>
        <div className="form-control">
          <span className="label-text">До дати</span>
          <input type="date" className="input input-bordered" value={dateTo}
                 onChange={e => setDateTo(e.target.value)} />
        </div>
        <div className="form-control">
          <span className="label-text">Кінець робочого дня</span>
          <input type="time" className="input input-bordered" value={workdayEnd}
                 onChange={e => setWorkdayEnd(e.target.value)} />
        </div>
        <button className="btn btn-primary" onClick={loadAll}>Оновити</button>
      </div>

      {loading ? (
        <div className="p-6">Завантаження…</div>
      ) : err ? (
        <div className="alert alert-error">{err}</div>
      ) : (
        <div className="grid grid-cols-1 lg:grid-cols-3 gap-4">

          <div className="bg-base-100 rounded-box border">
            <div className="p-4 border-b">
              <h2 className="text-lg font-semibold">Ранні виходи (за підрозділами)</h2>
              <div className="text-xs opacity-70">Останній вихід через КПП за день, якщо раніше {workdayEnd}</div>
            </div>

            <div className="h-96 px-2 pt-2">
              <ResponsiveContainer width="100%" height="100%">
                <BarChart data={chartEarly} margin={CHART_LAYOUT.margin}>
                  <CartesianGrid stroke={CHART_COLORS.grid} strokeDasharray="3 3" />
                  <XAxis
                    dataKey="name"
                    interval={0}
                    angle={-45}
                    textAnchor="end"
                    height={CHART_LAYOUT.xTickHeight}
                    tick={{ fill: CHART_COLORS.tick }}
                  />
                  <YAxis allowDecimals={false} tick={{ fill: CHART_COLORS.tick }} />
                  <Tooltip
                    wrapperStyle={WHITE_TOOLTIP.wrapperStyle}
                    contentStyle={WHITE_TOOLTIP.contentStyle}
                    itemStyle={WHITE_TOOLTIP.itemStyle}
                    labelStyle={WHITE_TOOLTIP.labelStyle}
                  />
                  <Legend
                    verticalAlign="bottom"
                    align="center"
                    height={28}
                    wrapperStyle={{ marginTop: 20, color: CHART_COLORS.legend }}
                  />
                  <Bar dataKey="value" name="Кількість" fill={CHART_COLORS.barLight} />
                </BarChart>
              </ResponsiveContainer>
            </div>

            <div className="overflow-x-auto mt-8">
              <table className="table">
                <thead><tr><th>Підрозділ</th><th className="w-28 text-right">Кількість</th></tr></thead>
                <tbody>
                {early.length === 0 ? (
                  <tr><td colSpan={2} className="text-center py-8">Немає даних</td></tr>
                ) : early.map(r => (
                  <tr key={String(r.departmentId ?? "none")}>
                    <td>{r.departmentName ?? "(без підрозділу)"}</td>
                    <td className="text-right">{r.earlyLeaves}</td>
                  </tr>
                ))}
                </tbody>
              </table>
            </div>
          </div>

          <div className="bg-base-100 rounded-box border">
            <div className="p-4 border-b">
              <h2 className="text-lg font-semibold">Найчастіше відвідувані приміщення</h2>
              <div className="text-xs opacity-70">За кількістю успішних входів у кімнати</div>
            </div>

            <div className="h-96 px-2 pt-2">
              <ResponsiveContainer width="100%" height="100%">
                <BarChart data={chartVisits} margin={CHART_LAYOUT.margin}>
                  <CartesianGrid stroke={CHART_COLORS.grid} strokeDasharray="3 3" />
                  <XAxis
                    dataKey="name"
                    interval={0}
                    angle={-45}
                    textAnchor="end"
                    height={CHART_LAYOUT.xTickHeight}
                    tick={{ fill: CHART_COLORS.tick }}
                  />
                  <YAxis allowDecimals={false} tick={{ fill: CHART_COLORS.tick }} />
                  <Tooltip
                    wrapperStyle={WHITE_TOOLTIP.wrapperStyle}
                    contentStyle={WHITE_TOOLTIP.contentStyle}
                    itemStyle={WHITE_TOOLTIP.itemStyle}
                    labelStyle={WHITE_TOOLTIP.labelStyle}
                  />
                  <Legend
                    verticalAlign="bottom"
                    align="center"
                    height={28}
                    wrapperStyle={{ marginTop: 20, color: CHART_COLORS.legend }}
                  />
                  <Bar dataKey="value" name="Візити" fill={CHART_COLORS.barLight2} />
                </BarChart>
              </ResponsiveContainer>
            </div>

            <div className="overflow-x-auto mt-8">
              <table className="table">
                <thead><tr><th>Приміщення</th><th className="w-28 text-right">Візити</th></tr></thead>
                <tbody>
                {visits.length === 0 ? (
                  <tr><td colSpan={2} className="text-center py-8">Немає даних</td></tr>
                ) : visits.map(r => (
                  <tr key={r.roomId}>
                    <td>{r.roomName}</td>
                    <td className="text-right">{r.visitCount}</td>
                  </tr>
                ))}
                </tbody>
              </table>
            </div>
          </div>

          <div className="bg-base-100 rounded-box border">
            <div className="p-4 border-b">
              <h2 className="text-lg font-semibold">Відмови у доступі співробітниками</h2>
              <div className="text-xs opacity-70">Кількість відхилиних спроб</div>
            </div>

            <div className="h-96 px-2 pt-2">
              <ResponsiveContainer width="100%" height="100%">
                <BarChart data={chartDenied} margin={CHART_LAYOUT.margin}>
                  <CartesianGrid stroke={CHART_COLORS.grid} strokeDasharray="3 3" />
                  <XAxis
                    dataKey="name"
                    interval={0}
                    angle={-45}
                    textAnchor="end"
                    height={CHART_LAYOUT.xTickHeight}
                    tick={{ fill: CHART_COLORS.tick }}
                  />
                  <YAxis allowDecimals={false} tick={{ fill: CHART_COLORS.tick }} />
                  <Tooltip
                    wrapperStyle={WHITE_TOOLTIP.wrapperStyle}
                    contentStyle={WHITE_TOOLTIP.contentStyle}
                    itemStyle={WHITE_TOOLTIP.itemStyle}
                    labelStyle={WHITE_TOOLTIP.labelStyle}
                  />
                  <Legend
                    verticalAlign="bottom"
                    align="center"
                    height={28}
                    wrapperStyle={{ marginTop: 20, color: CHART_COLORS.legend }}
                  />
                  <Bar dataKey="value" name="Відмов" fill={CHART_COLORS.barLight3} />
                </BarChart>
              </ResponsiveContainer>
            </div>

            <div className="overflow-x-auto mt-8">
              <table className="table">
                <thead><tr><th>Співробітник</th><th className="w-28 text-right">Відмов</th></tr></thead>
                <tbody>
                {denied.length === 0 ? (
                  <tr><td colSpan={2} className="text-center py-8">Немає даних</td></tr>
                ) : denied.map(r => (
                  <tr key={r.employeeId}>
                    <td>{r.employeeName}</td>
                    <td className="text-right">{r.deniedCount}</td>
                  </tr>
                ))}
                </tbody>
              </table>
            </div>
          </div>

        </div>
      )}
    </section>
  );
}
