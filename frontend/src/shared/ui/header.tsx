import { NavLink, useNavigate } from "react-router-dom";

export default function Header() {
  const nav = useNavigate();

  return (
    <header className="navbar bg-base-100 border-b sticky top-0 z-50">
      <div className="navbar-start">
        <button className="btn btn-ghost text-xl" onClick={() => nav("/")} aria-label="Varta">
          <span className="font-black tracking-wider">Varta</span>
        </button>
      </div>

      <div className="navbar-center">
        <ul className="menu menu-horizontal px-1 gap-2">
          <li><NavLink to="/employees" className={({isActive})=>isActive?"active font-semibold":""}>Співробітники</NavLink></li>
          <li><NavLink to="/departments" className={({isActive})=>isActive?"active font-semibold":""}>Підрозділи</NavLink></li>
          <li><NavLink to="/rooms" className={({isActive})=>isActive?"active font-semibold":""}>Приміщення</NavLink></li>
          <li><NavLink to="/access" className={({isActive})=>isActive?"active font-semibold":""}>Доступ департаментів</NavLink></li>
          <li><NavLink to="/events" className={({isActive})=>isActive?"active font-semibold":""}>Події</NavLink></li>
          <li><NavLink to="/analytics" className={({isActive})=>isActive?"active font-semibold":""}>Аналітика</NavLink></li>
        </ul>
      </div>

      <div className="navbar-end px-2"></div>
    </header>
  );
}
