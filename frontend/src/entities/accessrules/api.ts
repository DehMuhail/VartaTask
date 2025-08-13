import { http, toApiError } from "../../shared/api/http";
import type { DepartmentRoomAccessDTO } from "./types";

export const AccessRulesApi = {
  async list(): Promise<DepartmentRoomAccessDTO[]> {
    try { const r = await http.get<DepartmentRoomAccessDTO[]>("/departmentroomaccess"); return r.data; }
    catch (e) { throw toApiError(e); }
  },
  async create(dto: DepartmentRoomAccessDTO): Promise<DepartmentRoomAccessDTO> {
    try { const r = await http.post<DepartmentRoomAccessDTO>("/departmentroomaccess", dto); return r.data; }
    catch (e) { throw toApiError(e); }
  },
  async update(departmentId: number, roomId: number, allowed: boolean): Promise<void> {
    try { await http.put<void>(`/departmentroomaccess/${departmentId}/${roomId}`, allowed); }
    catch (e) { throw toApiError(e); }
  },
  async remove(departmentId: number, roomId: number): Promise<void> {
    try { await http.delete<void>(`/departmentroomaccess/${departmentId}/${roomId}`); }
    catch (e) { throw toApiError(e); }
  },
};
