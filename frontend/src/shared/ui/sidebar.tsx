import { useNavigate } from "react-router-dom";

export default function Sidebar() {
  const nav = useNavigate();
  return (
    <aside className="hidden md:block w-64 border-r bg-base-100">
      <div className="p-4">
        <h2 className="text-sm font-semibold text-base-content/70 uppercase">Швидкі дії</h2>
        <div className="mt-3 flex flex-col gap-2">
          <button className="btn btn-sm btn-primary" onClick={() => nav("/employees#new")}>
            Створити співробітника
          </button>
          <button className="btn btn-sm" onClick={() => nav("/departments#new")}>
            Створити підрозділ
          </button>
          <button className="btn btn-sm" onClick={() => nav("/rooms#new")}>
            Створити приміщення
          </button>
          <button className="btn btn-sm" onClick={() => nav("/access#new")}>
            Створити доступ департаменту
          </button>
          <button className="btn btn-sm" onClick={() => nav("/events#new")}>
            Створити подію
          </button>
        </div>
      </div>
    </aside>
  );
}
