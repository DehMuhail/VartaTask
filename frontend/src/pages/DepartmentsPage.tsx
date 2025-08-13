import { useEffect, useRef, useState } from "react";
import { useLocation } from "react-router-dom";
import { DepartmentsApi } from "../entities/departments/api";
import type { DepartmentReadDTO } from "../entities/departments/types";

export default function DepartmentsPage() {
  const { hash } = useLocation();

  const [rows, setRows] = useState<DepartmentReadDTO[]>([]);
  const [loading, setLoading] = useState(true);
  const [err, setErr] = useState<string>("");

  const createRef = useRef<HTMLDialogElement>(null);
  const [name, setName] = useState("");

  const editRef = useRef<HTMLDialogElement>(null);
  const [editId, setEditId] = useState<number | null>(null);
  const [editName, setEditName] = useState("");

  useEffect(() => { if (hash === "#new") createRef.current?.showModal(); }, [hash]);

  async function load() {
    setLoading(true);
    setErr("");
    try {
      setRows(await DepartmentsApi.list());
    } catch (e: any) {
      setErr(e.message || "Помилка завантаження");
    } finally {
      setLoading(false);
    }
  }
  useEffect(() => { load(); }, []);

  async function handleCreate() {
    if (!name.trim()) return;
    try {
      const created = await DepartmentsApi.create({ name: name.trim() });
      setRows(prev => [...prev, created]);
      createRef.current?.close();
      setName("");
    } catch (e: any) {
      alert(e.message || "Помилка створення підрозділу");
    }
  }

  function openEdit(d: DepartmentReadDTO) {
    setEditId(d.id);
    setEditName(d.name);
    editRef.current?.showModal();
  }

  async function handleUpdate() {
    if (!editId) return;
    if (!editName.trim()) return;
    try {
      await DepartmentsApi.update(editId, { name: editName.trim() });
      setRows(prev => prev.map(x => (x.id === editId ? { ...x, name: editName.trim() } : x)));
      editRef.current?.close();
    } catch (e: any) {
      alert(e.message || "Помилка оновлення підрозділу");
    }
  }

  async function handleDelete(id: number, name: string) {
    if (!confirm(`Видалити підрозділ «${name}»?`)) return;
    try {
      await DepartmentsApi.remove(id);
      setRows(prev => prev.filter(x => x.id !== id));
    } catch (e: any) {
      alert(e.message || "Неможливо видалити підрозділ (можливо, є пов’язані співробітники).");
    }
  }

  return (
    <section className="max-w-5xl mx-auto">
      <div className="breadcrumbs text-sm"><ul><li>Головна</li><li>Підрозділи</li></ul></div>

      <div className="flex items-center justify-between mt-2 mb-4">
        <h1 className="text-2xl font-bold">Підрозділи</h1>
        <button className="btn btn-primary" onClick={() => createRef.current?.showModal()}>
          Додати підрозділ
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
                <th className="w-16">ID</th>
                <th>Назва</th>
                <th className="w-40">К-сть співробітників</th>
                <th className="w-48">Дії</th>
              </tr>
            </thead>
            <tbody>
              {rows.length === 0 ? (
                <tr><td colSpan={4} className="text-center py-10">Немає підрозділів</td></tr>
              ) : rows.map(d => (
                <tr key={d.id}>
                  <td>{d.id}</td>
                  <td className="font-medium">{d.name}</td>
                  <td>{d.employeesCount}</td>
                  <td className="flex gap-2">
                    <button className="btn btn-sm" onClick={() => openEdit(d)}>Редагувати</button>
                    <button className="btn btn-sm btn-error" onClick={() => handleDelete(d.id, d.name)}>Видалити</button>
                  </td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      )}

      <dialog ref={createRef} className="modal">
        <div className="modal-box">
          <h3 className="font-bold text-lg mb-3">Новий підрозділ</h3>
          <label className="form-control">
            <span className="label-text">Назва *</span>
            <input className="input input-bordered" value={name} onChange={(e)=>setName(e.target.value)} />
          </label>
          <div className="modal-action">
            <button className="btn" onClick={()=>createRef.current?.close()}>Скасувати</button>
            <button className="btn btn-primary" onClick={handleCreate}>Зберегти</button>
          </div>
        </div>
        <form method="dialog" className="modal-backdrop"><button>close</button></form>
      </dialog>

      <dialog ref={editRef} className="modal">
        <div className="modal-box">
          <h3 className="font-bold text-lg mb-3">Редагувати підрозділ</h3>
          <label className="form-control">
            <span className="label-text">Назва *</span>
            <input className="input input-bordered" value={editName} onChange={(e)=>setEditName(e.target.value)} />
          </label>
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
