
import type { AccessEventReadDTO } from "../accessevents/types";
import type { EmployeeReadDTO } from "../employees/types";
import type { RoomReadDTO } from "../rooms/types";

export type EarlyLeaveByDepartmentDTO = {
  departmentId: number | null;
  departmentName: string | null;
  earlyLeaves: number;
};

export type RoomVisitStatDTO = {
  roomId: number;
  roomName: string;
  visitCount: number;
};

export type EmployeeDeniedStatDTO = {
  employeeId: number;
  employeeName: string;
  deniedCount: number;
};

function hhmmToMinutes(hhmm: string): number {
  const [hh, mm] = hhmm.split(":").map(Number);
  return (hh || 0) * 60 + (mm || 0);
}
function dateKey(d: Date): string {
  return d.toISOString().slice(0, 10);
}

export function computeEarlyLeavesByDepartment(
  events: AccessEventReadDTO[],
  employees: EmployeeReadDTO[],
  rooms: RoomReadDTO[],
  workdayEnd: string
): EarlyLeaveByDepartmentDTO[] {
  const cutoffMinutes = hhmmToMinutes(workdayEnd);
  const mainGateIds = new Set(rooms.filter(r => r.isMainGate).map(r => r.id));

  type GateDayKey = string;
  const lastByEmpDay = new Map<GateDayKey, AccessEventReadDTO>();

  for (const ev of events) {
    if (ev.status !== "Allowed") continue;
    if (!mainGateIds.has(ev.roomId)) continue;
    const when = new Date(ev.eventTime);
    const key = `${ev.employeeId}|${dateKey(when)}`;
    const prev = lastByEmpDay.get(key);
    if (!prev || new Date(prev.eventTime) < when) lastByEmpDay.set(key, ev);
  }

  const earlyByEmp = new Map<number, number>();
  for (const last of lastByEmpDay.values()) {
    if (last.direction !== "Out") continue;
    const t = new Date(last.eventTime);
    const minutes = t.getHours() * 60 + t.getMinutes();
    if (minutes < cutoffMinutes) {
      earlyByEmp.set(last.employeeId, (earlyByEmp.get(last.employeeId) || 0) + 1);
    }
  }

  const emp2dep = new Map<number, { id: number | null; name: string | null }>();
  for (const e of employees) {
    emp2dep.set(e.id, { id: e.departmentId ?? null, name: e.departmentName ?? null });
  }

  const byDep = new Map<string, EarlyLeaveByDepartmentDTO>();
  for (const [empId, cnt] of earlyByEmp) {
    const dep = emp2dep.get(empId) ?? { id: null, name: null };
    const key = String(dep.id ?? "none");
    const cur = byDep.get(key) ?? { departmentId: dep.id, departmentName: dep.name ?? "(без підрозділу)", earlyLeaves: 0 };
    cur.earlyLeaves += cnt;
    byDep.set(key, cur);
  }

  return Array.from(byDep.values()).sort((a, b) => b.earlyLeaves - a.earlyLeaves);
}

export function computeRoomVisits(
  events: AccessEventReadDTO[],
  rooms: RoomReadDTO[]
): RoomVisitStatDTO[] {
  const mainGateIds = new Set(rooms.filter(r => r.isMainGate).map(r => r.id));
  const byRoom = new Map<number, number>();
  const roomName = new Map<number, string>();
  for (const r of rooms) roomName.set(r.id, r.name);

  for (const ev of events) {
    if (ev.status !== "Allowed") continue;
    if (ev.direction !== "In") continue;
    if (mainGateIds.has(ev.roomId)) continue;
    byRoom.set(ev.roomId, (byRoom.get(ev.roomId) || 0) + 1);
    if (!roomName.has(ev.roomId)) roomName.set(ev.roomId, ev.roomName);
  }

  const out: RoomVisitStatDTO[] = [];
  for (const [roomId, visitCount] of byRoom) {
    out.push({ roomId, visitCount, roomName: roomName.get(roomId) || `Кімн. ${roomId}` });
  }
  return out.sort((a, b) => b.visitCount - a.visitCount);
}

export function computeDeniedAttempts(
  events: AccessEventReadDTO[]
): EmployeeDeniedStatDTO[] {
  const byEmp = new Map<number, EmployeeDeniedStatDTO>();
  for (const ev of events) {
    if (ev.status !== "Denied") continue;
    const cur = byEmp.get(ev.employeeId) ?? { employeeId: ev.employeeId, employeeName: ev.employeeName, deniedCount: 0 };
    cur.deniedCount += 1;
    byEmp.set(ev.employeeId, cur);
  }
  return Array.from(byEmp.values()).sort((a, b) => b.deniedCount - a.deniedCount);
}

