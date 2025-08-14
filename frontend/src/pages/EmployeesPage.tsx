import { useEffect, useMemo, useRef, useState } from "react";
import { useLocation } from "react-router-dom";
import { EmployeesApi } from "../entities/employees/api";
import type { EmployeeCreateDTO, EmployeeReadDTO } from "../entities/employees/types";
import { DepartmentsApi } from "../entities/departments/api";
import type { DepartmentReadDTO } from "../entities/departments/types";
import AutocompleteSelect from "../shared/ui/autocompleteselect";

export default function EmployeesPage() {
  const { search, hash } = useLocation();
  const params = new URLSearchParams(search);
  const [q, setQ] = useState(params.get("q") ?? "");

  const [deps, setDeps] = useState<DepartmentReadDTO[]>([]);
  const [rows, setRows] = useState<EmployeeReadDTO[]>([]);
  const [loading, setLoading] = useState(true);
  const [err, setErr] = useState<string>("");

  const createRef = useRef<HTMLDialogElement>(null);
  const [form, setForm] = useState<EmployeeCreateDTO>({
    firstName: "", secondName: "", thirdName: "", position: "", departmentId: null,
  });

  const editRef = useRef<HTMLDialogElement>(null);
  const [editId, setEditId] = useState<number | null>(null);
  const [edit, setEdit] = useState<EmployeeCreateDTO>({
    firstName: "", secondName: "", thirdName: "", position: "", departmentId: null,
  });

  useEffect(() => { if (hash === "#new") createRef.current?.showModal(); }, [hash]);

  async function loadAll() {
    setLoading(true); setErr("");
    try {
      const [d, e] = await Promise.all([DepartmentsApi.list(), EmployeesApi.list()]);
      setDeps(d);
      setRows(e);
      if (d.length === 0) {
        setErr("Спочатку створіть хоча б один підрозділ, потім додайте співробітника.");
      }
    } catch (e: any) {
      setErr(e.message || "Помилка завантаження");
    } finally { setLoading(false); }
  }
  useEffect(() => { loadAll(); }, []);

  const filtered = useMemo(() => {
    if (!q.trim()) return rows;
    const s = q.trim().toLowerCase();
    return rows.filter(e => {
      const name = `${e.secondName} ${e.firstName} ${e.thirdName ?? ""}`.toLowerCase();
      return name.includes(s) || String(e.id) === s || (e.departmentName ?? "").toLowerCase().includes(s);
    });
  }, [rows, q]);

  async function handleCreate() {
    if (!form.firstName.trim() || !form.secondName.trim() || !form.position.trim() || !form.departmentId) {
      alert("Заповніть обов'язкові поля та оберіть підрозділ");
      return;
    }
    try {
      const created = await EmployeesApi.create({
        ...form,
        thirdName: form.thirdName?.trim() || null,
      });
      setRows(prev => [...prev, created]);
      createRef.current?.close();
      setForm({ firstName: "", secondName: "", thirdName: "", position: "", departmentId: deps[0]?.id ?? null });
    } catch (e: any) {
      alert(e.message || "Помилка створення співробітника");
    }
  }

  function openEdit(row: EmployeeReadDTO) {
    setEditId(row.id);
    setEdit({
      firstName: row.firstName,
      secondName: row.secondName,
      thirdName: row.thirdName ?? "",
      position: row.position,
      departmentId: row.departmentId,
    });
    editRef.current?.showModal();
  }

  async function handleUpdate() {
    if (!editId) return;
    if (!edit.firstName.trim() || !edit.secondName.trim() || !edit.position.trim() || !edit.departmentId) {
      alert("Заповніть обов'язкові поля та оберіть підрозділ");
      return;
    }
    try {
      await EmployeesApi.update(editId, {
        ...edit,
        thirdName: edit.thirdName?.trim() || null,
      });
      setRows(prev => prev.map(x => x.id === editId
        ? {
            ...x,
            firstName: edit.firstName,
            secondName: edit.secondName,
            thirdName: edit.thirdName?.trim() || null,
            position: edit.position,
            departmentId: edit.departmentId,
            departmentName: deps.find(d => d.id === edit.departmentId!)?.name ?? x.departmentName,
          }
        : x
      ));
      editRef.current?.close();
    } catch (e: any) {
      alert(e.message || "Помилка оновлення співробітника");
    }
  }

  async function handleDelete(id: number, displayName: string) {
    if (!confirm(`Видалити співробітника «${displayName}»?`)) return;
    try {
      await EmployeesApi.remove(id);
      setRows(prev => prev.filter(x => x.id !== id));
    } catch (e: any) {
      alert(e.message || "Помилка видалення співробітника");
    }
  }

  const selectedDeptCreate = deps.find(d => d.id === (form.departmentId ?? 0)) ?? null;

  const fetchDepartments = async (query: string): Promise<DepartmentReadDTO[]> => {
    const ql = query.trim().toLowerCase();
    if (!ql) return deps;
    return deps.filter(d => d.name.toLowerCase().includes(ql));
  };

  return (
    <section className="max-w-7xl mx-auto">
      <div className="breadcrumbs text-sm"><ul><li>Головна</li><li>Співробітники</li></ul></div>

      <div className="flex items-center justify-between mt-2 mb-4">
        <h1 className="text-2xl font-bold">Співробітники</h1>
        <button className="btn btn-primary" onClick={() => createRef.current?.showModal()} disabled={deps.length === 0}>
          Додати співробітника
        </button>
      </div>

      <div className="flex flex-col md:flex-row md:items-center gap-3 md:gap-4 mb-4">
        <label className="input input-bordered flex items-center gap-2 max-w-md">
          <input
            type="search"
            className="grow"
            placeholder="Пошук по ПІБ / ID / підрозділу"
            value={q}
            onChange={(e) => setQ(e.target.value)}
          />
        </label>
        {deps.length === 0 && (
          <div className="alert alert-warning mt-2">
            <span>Немає підрозділів. Спочатку створіть підрозділ у відповідному розділі.</span>
          </div>
        )}
      </div>

      {loading ? (
        <div className="p-6">Завантаження…</div>
      ) : err && rows.length === 0 ? (
        <div className="alert alert-warning">{err}</div>
      ) : (
        <div className="overflow-x-auto bg-base-100 rounded-box border">
          <table className="table table-zebra">
            <thead>
              <tr>
                <th className="w-16">ID</th>
                <th>ПІБ</th>
                <th>Посада</th>
                <th>Підрозділ</th>
                <th className="w-48">Дії</th>
              </tr>
            </thead>
            <tbody>
              {filtered.length === 0 ? (
                <tr><td colSpan={5} className="text-center py-10">Немає співробітників</td></tr>
              ) : filtered.map(r => (
                <tr key={r.id}>
                  <td>{r.id}</td>
                  <td className="font-medium">{`${r.secondName} ${r.firstName} ${r.thirdName ?? ""}`.trim()}</td>
                  <td>{r.position}</td>
                  <td>{r.departmentName ?? "—"}</td>
                  <td className="flex gap-2">
                    <button className="btn btn-sm" onClick={() => openEdit(r)}>Редагувати</button>
                    <button className="btn btn-sm btn-error" onClick={() => handleDelete(r.id, `${r.secondName} ${r.firstName}`)}>Видалити</button>
                  </td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      )}

      <dialog ref={createRef} className="modal">
        <div className="modal-box">
          <h3 className="font-bold text-lg mb-3">Новий співробітник</h3>
          <div className="grid grid-cols-1 md:grid-cols-2 gap-3">
            <label className="form-control">
              <span className="label-text">Прізвище *</span>
              <input className="input input-bordered" value={form.secondName} onChange={(e)=>setForm(f=>({...f, secondName: e.target.value}))} />
            </label>
            <label className="form-control">
              <span className="label-text">Ім’я *</span>
              <input className="input input-bordered" value={form.firstName} onChange={(e)=>setForm(f=>({...f, firstName: e.target.value}))} />
            </label>
            <label className="form-control">
              <span className="label-text">По батькові</span>
              <input className="input input-bordered" value={form.thirdName ?? ""} onChange={(e)=>setForm(f=>({...f, thirdName: e.target.value}))} />
            </label>
            <label className="form-control">
              <span className="label-text">Посада *</span>
              <input className="input input-bordered" value={form.position} onChange={(e)=>setForm(f=>({...f, position: e.target.value}))} />
            </label>
                  <div className="md:col-span-2">
              <AutocompleteSelect<DepartmentReadDTO>
                label="Підрозділ"
                value={selectedDeptCreate}
                onChange={(d) => setForm(f => ({ ...f, departmentId: d ? d.id : null }))}
                fetchOptions={fetchDepartments}
                getOptionLabel={(d) => d.name}
                getOptionValue={(d) => d.id}
                placeholder="Оберіть підрозділ"
                required
              />
            </div>
          </div>
          <div className="modal-action">
            <button className="btn" onClick={()=>createRef.current?.close()}>Скасувати</button>
            <button className="btn btn-primary" onClick={handleCreate} disabled={deps.length===0}>Зберегти</button>
          </div>
        </div>
        <form method="dialog" className="modal-backdrop"><button>close</button></form>
      </dialog>

      <dialog ref={editRef} className="modal">
        <div className="modal-box">
          <h3 className="font-bold text-lg mb-3">Редагувати співробітника</h3>
          <div className="grid grid-cols-1 md:grid-cols-2 gap-3">
            <label className="form-control">
              <span className="label-text">Прізвище *</span>
              <input className="input input-bordered" value={edit.secondName} onChange={(e)=>setEdit(f=>({...f, secondName: e.target.value}))} />
            </label>
            <label className="form-control">
              <span className="label-text">Ім’я *</span>
              <input className="input input-bordered" value={edit.firstName} onChange={(e)=>setEdit(f=>({...f, firstName: e.target.value}))} />
            </label>
            <label className="form-control">
              <span className="label-text">По батькові</span>
              <input className="input input-bordered" value={edit.thirdName ?? ""} onChange={(e)=>setEdit(f=>({...f, thirdName: e.target.value}))} />
            </label>
            <label className="form-control">
              <span className="label-text">Посада *</span>
              <input className="input input-bordered" value={edit.position} onChange={(e)=>setEdit(f=>({...f, position: e.target.value}))} />
            </label>
            <label className="form-control md:col-span-2">
              <span className="label-text">Підрозділ</span>
              <select
                className="select select-bordered"
                value={edit.departmentId ?? 0}
                onChange={(e)=>setEdit(f=>({...f, departmentId: Number(e.target.value) || null}))}
              >
                <option value={0} disabled>Оберіть підрозділ</option>
                {deps.map(d => <option key={d.id} value={d.id}>{d.name}</option>)}
              </select>
            </label>
          </div>
          <div className="modal-action">
            <button className="btn" onClick={()=>editRef.current?.close()}>Скасувати</button>
            <button className="btn btn-primary" onClick={handleUpdate} disabled={!editId}>Зберегти</button>
          </div>
        </div>
        <form method="dialog" className="modal-backdrop"><button>close</button></form>
      </dialog>
    </section>
  );
}
