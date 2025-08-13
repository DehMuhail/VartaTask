import { http, toApiError } from "../../shared/api/http";
import type { RoomCreateDTO, RoomReadDTO } from "./types";

export const RoomsApi = {
  async list(): Promise<RoomReadDTO[]> {
    try { const r = await http.get<RoomReadDTO[]>("/rooms"); return r.data; }
    catch (e) { throw toApiError(e); }
  },
  async create(payload: RoomCreateDTO): Promise<RoomReadDTO> {
    try { const r = await http.post<RoomReadDTO>("/rooms", payload); return r.data; }
    catch (e) { throw toApiError(e); }
  },
  async update(id: number, payload: RoomCreateDTO): Promise<void> {
    try { await http.put<void>(`/rooms/${id}`, payload); }
    catch (e) { throw toApiError(e); }
  },
  async remove(id: number): Promise<void> {
    try { await http.delete<void>(`/rooms/${id}`); }
    catch (e) { throw toApiError(e); }
  },
};
