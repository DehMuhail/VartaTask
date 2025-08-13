import { useEffect, useRef, useState } from "react";
import { useLocation } from "react-router-dom";
import { RoomsApi } from "../entities/rooms/api";
import type { RoomReadDTO } from "../entities/rooms/types";

export default function RoomsPage() {
  const { hash } = useLocation();
  const [rows, setRows] = useState<RoomReadDTO[]>([]);
  const [loading, setLoading] = useState(true);
  const [err, setErr] = useState("");

  const createRef = useRef<HTMLDialogElement>(null);
  const [name, setName] = useState("");
  const [isMainGate, setIsMainGate] = useState(false);

  const editRef = useRef<HTMLDialogElement>(null);
  const [editId, setEditId] = useState<number | null>(null);
  const [editName, setEditName] = useState("");
  const [editMain, setEditMain] = useState(false);

  useEffect(() => { if (hash === "#new") createRef.current?.showModal(); }, [hash]);

  async function load() {
    setLoading(true); setErr("");
    try { setRows(await RoomsApi.list()); } 
    catch (e:any) { setErr(e.message || "Помилка завантаження"); }
    finally { setLoading(false); }
  }
  useEffect(() => { load(); }, []);

  async function handleCreate() {
    if (!name.trim()) return;
    try {
      const created = await RoomsApi.create({ name: name.trim(), isMainGate });
      setRows(p => [...p, created]);
      createRef.current?.close();
      setName(""); setIsMainGate(false);
    } catch (e:any) { alert(e.message || "Помилка створення приміщення"); }
  }

  function openEdit(r: RoomReadDTO) {
    setEditId(r.id); setEditName(r.name); setEditMain(r.isMainGate);
    editRef.current?.showModal();
  }

  async function handleUpdate() {
    if (!editId || !editName.trim()) return;
    try {
      await RoomsApi.update(editId, { name: editName.trim(), isMainGate: editMain });
      setRows(p => p.map(x => x.id === editId ? { ...x, name: editName.trim(), isMainGate: editMain } : x));
      editRef.current?.close();
    } catch (e:any) { alert(e.message || "Помилка оновлення приміщення"); }
  }

  async function handleDelete(id: number, name: string) {
    if (!confirm(`Видалити приміщення «${name}»?`)) return;
    try { await RoomsApi.remove(id); setRows(p => p.filter(x => x.id !== id)); }
    catch (e:any) { alert(e.message || "Не вдалося видалити (є пов'язані події)."); }
  }

  return (
    <section className="max-w-5xl mx-auto">
      <div className="breadcrumbs text-sm"><ul><li>Головна</li><li>Приміщення</li></ul></div>

      <div className="flex items-center justify-between mt-2 mb-4">
        <h1 className="text-2xl font-bold">Приміщення</h1>
        <button className="btn btn-primary" onClick={() => createRef.current?.showModal()}>
          Створити приміщення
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
                <th className="w-40">Головний прохід</th>
                <th className="w-40">Подій</th>
                <th className="w-48">Дії</th>
              </tr>
            </thead>
            <tbody>
              {rows.length === 0 ? (
                <tr><td colSpan={5} className="text-center py-10">Немає приміщень</td></tr>
              ) : rows.map(r => (
                <tr key={r.id}>
                  <td>{r.id}</td>
                  <td className="font-medium">{r.name}</td>
                  <td>{r.isMainGate ? "Так" : "Ні"}</td>
                  <td>{r.eventsCount}</td>
                  <td className="flex gap-2">
                    <button className="btn btn-sm" onClick={() => openEdit(r)}>Редагувати</button>
                    <button className="btn btn-sm btn-error" onClick={() => handleDelete(r.id, r.name)}>Видалити</button>
                  </td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      )}

      <dialog ref={createRef} className="modal">
        <div className="modal-box">
          <h3 className="font-bold text-lg mb-3">Нове приміщення</h3>
          <label className="form-control">
            <span className="label-text">Назва *</span>
            <input className="input input-bordered" value={name} onChange={e=>setName(e.target.value)} />
          </label>
          <label className="label cursor-pointer mt-3">
            <span className="label-text">Головний прохід</span>
            <input type="checkbox" className="toggle" checked={isMainGate} onChange={e=>setIsMainGate(e.target.checked)} />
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
          <h3 className="font-bold text-lg mb-3">Редагувати приміщення</h3>
          <label className="form-control">
            <span className="label-text">Назва *</span>
            <input className="input input-bordered" value={editName} onChange={e=>setEditName(e.target.value)} />
          </label>
          <label className="label cursor-pointer mt-3">
            <span className="label-text">Головний прохід</span>
            <input type="checkbox" className="toggle" checked={editMain} onChange={e=>setEditMain(e.target.checked)} />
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
