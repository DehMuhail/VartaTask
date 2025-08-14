import { useEffect, useRef, useState } from "react";
import type { DepartmentReadDTO } from "../entities/departments/types";
import type { RoomReadDTO } from "../entities/rooms/types";
import type { DepartmentRoomAccessDTO } from "../entities/accessrules/types";
import { DepartmentsApi } from "../entities/departments/api";
import { RoomsApi } from "../entities/rooms/api";
import { AccessRulesApi } from "../entities/accessrules/api";
import { useLocation } from "react-router-dom";
import AutocompleteSelect from "../shared/ui/autocompleteselect";

export default function AccessRulesPage() {
  const { hash } = useLocation();
  const [deps, setDeps] = useState<DepartmentReadDTO[]>([]);
  const [rooms, setRooms] = useState<RoomReadDTO[]>([]);
  const [rows, setRows] = useState<DepartmentRoomAccessDTO[]>([]);
  const [loading, setLoading] = useState(true);
  const [err, setErr] = useState("");

  const createRef = useRef<HTMLDialogElement>(null);
  const [depId, setDepId] = useState<number | 0>(0);
  const [roomId, setRoomId] = useState<number | 0>(0);
  const [allowed, setAllowed] = useState(true);

  useEffect(() => { if (hash === "#new") createRef.current?.showModal(); }, [hash]);

  async function loadAll() {
    setLoading(true); setErr("");
    try {
      const [d, r, a] = await Promise.all([DepartmentsApi.list(), RoomsApi.list(), AccessRulesApi.list()]);
      setDeps(d); setRooms(r); setRows(a);
    } catch (e:any) { setErr(e.message || "Помилка завантаження"); }
    finally { setLoading(false); }
  }
  useEffect(() => { loadAll(); }, []);

  async function handleCreate() {
    if (!depId || !roomId) { alert("Оберіть підрозділ та приміщення"); return; }
    try {
      const created = await AccessRulesApi.create({
        departmentId: depId, roomId: roomId, allowed,
      });
      setRows(p => [...p, created]);
      createRef.current?.close();
      setDepId(0); setRoomId(0); setAllowed(true);
    } catch (e:any) {
      alert(e.message || "Помилка створення доступу (можливо, така пара вже існує).");
    }
  }

  async function toggleAllowed(rule: DepartmentRoomAccessDTO) {
    try {
      const next = !rule.allowed;
      await AccessRulesApi.update(rule.departmentId, rule.roomId, next);
      setRows(p => p.map(x => (x.departmentId === rule.departmentId && x.roomId === rule.roomId) ? { ...x, allowed: next } : x));
    } catch (e:any) { alert(e.message || "Помилка оновлення правила"); }
  }

  async function remove(rule: DepartmentRoomAccessDTO) {
    if (!confirm(`Видалити правило: ${rule.departmentName ?? rule.departmentId} → ${rule.roomName ?? rule.roomId}?`)) return;
    try { 
      await AccessRulesApi.remove(rule.departmentId, rule.roomId);
      setRows(p => p.filter(x => !(x.departmentId === rule.departmentId && x.roomId === rule.roomId)));
    } catch (e:any) { alert(e.message || "Помилка видалення правила"); }
  }

  const selectedDept = deps.find(d => d.id === depId) ?? null;
  const selectedRoom = rooms.find(r => r.id === roomId) ?? null;

  const fetchDepartments = async (query: string): Promise<DepartmentReadDTO[]> => {
    const q = query.trim().toLowerCase();
    if (!q) return deps;
    return deps.filter(d => d.name.toLowerCase().includes(q));
  };

  const fetchRooms = async (query: string): Promise<RoomReadDTO[]> => {
    const q = query.trim().toLowerCase();
    if (!q) return rooms;
    return rooms.filter(r => r.name.toLowerCase().includes(q));
  };


  return (
    <section className="max-w-6xl mx-auto">
      <div className="breadcrumbs text-sm"><ul><li>Головна</li><li>Доступ департаментів</li></ul></div>

      <div className="flex items-center justify-between mt-2 mb-4">
        <h1 className="text-2xl font-bold">Доступ департаментів</h1>
        <button className="btn btn-primary" onClick={() => createRef.current?.showModal()}>
          Створити доступ
        </button>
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
                <th>Підрозділ</th>
                <th>Приміщення</th>
                <th className="w-40">Дозволено</th>
                <th className="w-40">Дії</th>
              </tr>
            </thead>
            <tbody>
              {rows.length === 0 ? (
                <tr><td colSpan={4} className="text-center py-10">Немає правил доступу</td></tr>
              ) : rows.map(r => (
                <tr key={`${r.departmentId}:${r.roomId}`}>
                  <td>{r.departmentName ?? r.departmentId}</td>
                  <td>{r.roomName ?? r.roomId}</td>
                  <td>
                    <input
                      type="checkbox"
                      className="toggle"
                      checked={r.allowed}
                      onChange={() => toggleAllowed(r)}
                    />
                  </td>
                  <td className="flex gap-2">
                    <button className="btn btn-sm btn-error" onClick={() => remove(r)}>Видалити</button>
                  </td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      )}

      <dialog ref={createRef} className="modal">
        <div className="modal-box">
          <h3 className="font-bold text-lg mb-3">Нове правило доступу</h3>
          <div className="grid grid-cols-1 md:grid-cols-2 gap-3">
            <AutocompleteSelect<DepartmentReadDTO>
              label="Підрозділ"
              value={selectedDept}
              onChange={(d) => setDepId(d ? d.id : 0)}
              fetchOptions={fetchDepartments}
              getOptionLabel={(d) => d.name}
              getOptionValue={(d) => d.id}
              placeholder="Оберіть підрозділ"
              required
            />
            <AutocompleteSelect<RoomReadDTO>
              label="Приміщення"
              value={selectedRoom}
              onChange={(r) => setRoomId(r ? r.id : 0)}
              fetchOptions={fetchRooms}
              getOptionLabel={(r) => r.name}
              getOptionValue={(r) => r.id}
              placeholder="Оберіть приміщення"
              required
            />
            <label className="label cursor-pointer md:col-span-2">
              <span className="label-text">Дозволено</span>
              <input type="checkbox" className="toggle" checked={allowed} onChange={e=>setAllowed(e.target.checked)} />
            </label>
          </div>
          <div className="modal-action">
            <button className="btn" onClick={()=>createRef.current?.close()}>Скасувати</button>
            <button className="btn btn-primary" onClick={handleCreate}>Зберегти</button>
          </div>
        </div>
        <form method="dialog" className="modal-backdrop"><button>close</button></form>
      </dialog>
    </section>
  );
}
