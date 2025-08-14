import { useEffect, useMemo, useRef, useState } from "react";
import type { EmployeeReadDTO } from "../entities/employees/types";
import type { RoomReadDTO } from "../entities/rooms/types";
import type { AccessEventReadDTO, AccessEventCreateDTO, AccessStatus } from "../entities/accessevents/types";
import { EmployeesApi } from "../entities/employees/api";
import { RoomsApi } from "../entities/rooms/api";
import { AccessEventsApi } from "../entities/accessevents/api";
import { useLocation } from "react-router-dom";
import AutocompleteSelect from "../shared/ui/autocompleteselect";

function explainReason(status: AccessStatus, reason?: string | null) {
  if (status === "Allowed") return "Доступ дозволено (OK)";
  switch (reason) {
    case "NO_POLICY": return "Доступ заборонено: немає політики для підрозділу.";
    case "DEPARTMENT_POLICY": return "Доступ заборонено політикою підрозділу.";
    default: return "Доступ заборонено.";
  }
}

export default function AccessEventsPage() {
  const { hash } = useLocation();

  const [employees, setEmployees] = useState<EmployeeReadDTO[]>([]);
  const [rooms, setRooms] = useState<RoomReadDTO[]>([]);
  const [rows, setRows] = useState<AccessEventReadDTO[]>([]);
  const [loading, setLoading] = useState(true);
  const [err, setErr] = useState("");

  const [q, setQ] = useState("");

  const createRef = useRef<HTMLDialogElement>(null);
  const resultRef = useRef<HTMLDialogElement>(null);
  const [form, setForm] = useState<AccessEventCreateDTO>({ employeeId: 0, roomId: 0, direction: "In" });
  const [result, setResult] = useState<AccessEventReadDTO | null>(null);

  useEffect(() => { if (hash === "#new") createRef.current?.showModal(); }, [hash]);

  async function loadAll() {
    setLoading(true); setErr("");
    try {
      const [e, r, a] = await Promise.all([EmployeesApi.list(), RoomsApi.list(), AccessEventsApi.list({ pageSize: 100 })]);
      setEmployees(e); setRooms(r); setRows(a);
    } catch (e:any) { setErr(e.message || "Помилка завантаження"); }
    finally { setLoading(false); }
  }
  useEffect(() => { loadAll(); }, []);

  const filtered = useMemo(() => {
    const s = q.trim().toLowerCase();
    if (!s) return rows;
    return rows.filter(ev =>
      ev.employeeName.toLowerCase().includes(s) ||
      ev.roomName.toLowerCase().includes(s) ||
      String(ev.id) === s
    );
  }, [rows, q]);

  async function handleCreate() {
    if (!form.employeeId || !form.roomId) { alert("Оберіть співробітника та приміщення"); return; }
    try {
      const created = await AccessEventsApi.create({ ...form, eventTime: null });
      setRows(p => [created, ...p]); 
      setResult(created);
      createRef.current?.close();
      resultRef.current?.showModal(); 
      setForm({ employeeId: 0, roomId: 0, direction: "In" });
    } catch (e:any) { alert(e.message || "Помилка створення події"); }
  }

  async function remove(id: number) {
    if (!confirm(`Видалити подію #${id}?`)) return;
    try { await AccessEventsApi.remove(id); setRows(p => p.filter(x => x.id !== id)); }
    catch (e:any) { alert(e.message || "Помилка видалення події"); }
  }

  const selectedEmployee = employees.find(e => e.id === form.employeeId) ?? null;
  const selectedRoom = rooms.find(r => r.id === form.roomId) ?? null;

  const employeeLabel = (e: EmployeeReadDTO) =>
  `${e.secondName} ${e.firstName}${e.thirdName ? ` ${e.thirdName}` : ""}${e.departmentName ? ` — ${e.departmentName}` : ""}`;

  const fetchEmployees = async (query: string): Promise<EmployeeReadDTO[]> => {
    const ql = query.trim().toLowerCase();
    if (!ql) return employees;
    return employees.filter(e => {
      const fio = [e.secondName, e.firstName, e.thirdName ?? ""].join(" ").toLowerCase();
      return fio.includes(ql) || (e.departmentName?.toLowerCase().includes(ql) ?? false);
    });
  };

    const fetchRooms = async (query: string): Promise<RoomReadDTO[]> => {
    const ql = query.trim().toLowerCase();
    if (!ql) return rooms;
    return rooms.filter(r => r.name.toLowerCase().includes(ql));
  };

  return (
    <section className="max-w-7xl mx-auto">
      <div className="breadcrumbs text-sm"><ul><li>Головна</li><li>Події</li></ul></div>

      <div className="flex items-center justify-between mt-2 mb-4">
        <h1 className="text-2xl font-bold">Події пропускного пункту</h1>
        <button className="btn btn-primary" onClick={() => createRef.current?.showModal()}>
          Нова подія
        </button>
      </div>

      <div className="mb-4 max-w-md">
        <label className="input input-bordered flex items-center gap-2">
          <input
            type="search" className="grow" placeholder="Пошук: ПІБ / приміщення / ID"
            value={q} onChange={e=>setQ(e.target.value)}
          />
        </label>
      </div>

      {loading ? (
        <div className="p-6">Завантаження…</div>
      ) : err ? (
        <div className="alert alert-error">{err}</div>
      ) : (
        <div className="overflow-x-auto bg-base-100 rounded-box border">
          <table className="table table-zebra">
            <thead>
              <tr>
                <th className="w-20">ID</th>
                <th>Співробітник</th>
                <th>Приміщення</th>
                <th className="w-28">Напрям</th>
                <th className="w-28">Статус</th>
                <th>Причина</th>
                <th className="w-44">Час</th>
                <th className="w-28">Дії</th>
              </tr>
            </thead>
            <tbody>
              {filtered.length === 0 ? (
                <tr><td colSpan={8} className="text-center py-10">Немає подій</td></tr>
              ) : filtered.map(ev => (
                <tr key={ev.id}>
                  <td>{ev.id}</td>
                  <td className="font-medium">{ev.employeeName}</td>
                  <td>{ev.roomName}</td>
                  <td>{ev.direction === "In" ? "Вхід" : "Вихід"}</td>
                  <td>
                    <span className={`badge ${ev.status === "Allowed" ? "badge-success" : "badge-error"}`}>
                      {ev.status === "Allowed" ? "Дозволено" : "Заборонено"}
                    </span>
                  </td>
                  <td>{explainReason(ev.status, ev.reason)}</td>
                  <td>{new Date(ev.eventTime).toLocaleString()}</td>
                  <td>
                    <button className="btn btn-xs btn-error" onClick={() => remove(ev.id)}>Видалити</button>
                  </td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      )}

      <dialog ref={createRef} className="modal">
        <div className="modal-box">
          <h3 className="font-bold text-lg mb-3">Нова подія</h3>
          <div className="grid grid-cols-1 md:grid-cols-2 gap-3">
                       <AutocompleteSelect<EmployeeReadDTO>
              label="Співробітник"
              value={selectedEmployee}
              onChange={(e) => setForm(f => ({ ...f, employeeId: e ? e.id : 0 }))}
              fetchOptions={fetchEmployees}
              getOptionLabel={employeeLabel}
              getOptionValue={(e) => e.id}
              placeholder="Оберіть співробітника"
              required
            />

            <AutocompleteSelect<RoomReadDTO>
              label="Приміщення"
              value={selectedRoom}
              onChange={(r) => setForm(f => ({ ...f, roomId: r ? r.id : 0 }))}
              fetchOptions={fetchRooms}
              getOptionLabel={(r) => r.name}
              getOptionValue={(r) => r.id}
              placeholder="Оберіть приміщення"
              required
            />
            <label className="form-control md:col-span-2">
              <span className="label-text">Напрям *</span>
              <div className="join">
                <input type="radio" name="dir" className="btn join-item"
                  checked={form.direction === "In"} onChange={()=>setForm(f=>({...f, direction:"In"}))}
                  aria-label="Вхід" />
                <input type="radio" name="dir" className="btn join-item"
                  checked={form.direction === "Out"} onChange={()=>setForm(f=>({...f, direction:"Out"}))}
                  aria-label="Вихід" />
              </div>
            </label>
          </div>
          <div className="modal-action">
            <button className="btn" onClick={()=>createRef.current?.close()}>Скасувати</button>
            <button className="btn btn-primary" onClick={handleCreate}>Застосувати</button>
          </div>
        </div>
        <form method="dialog" className="modal-backdrop"><button>close</button></form>
      </dialog>

      <dialog ref={resultRef} className="modal">
        <div className="modal-box">
          <h3 className="font-bold text-lg mb-3">Результат перевірки</h3>
          {!result ? (
            <div>—</div>
          ) : (
            <div className="space-y-2">
              <div><b>Співробітник:</b> {result.employeeName}</div>
              <div><b>Приміщення:</b> {result.roomName}</div>
              <div>
                <b>Статус:</b>{" "}
                <span className={`badge ${result.status === "Allowed" ? "badge-success" : "badge-error"}`}>
                  {result.status === "Allowed" ? "Дозволено" : "Заборонено"}
                </span>
              </div>
              <div><b>Пояснення:</b> {explainReason(result.status, result.reason)}</div>
              <div><b>Час:</b> {new Date(result.eventTime).toLocaleString()}</div>
            </div>
          )}
          <div className="modal-action">
            <button className="btn btn-primary" onClick={()=>resultRef.current?.close()}>ОК</button>
          </div>
        </div>
        <form method="dialog" className="modal-backdrop"><button>close</button></form>
      </dialog>
    </section>
  );
}
