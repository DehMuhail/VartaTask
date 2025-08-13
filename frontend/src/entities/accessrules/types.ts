export type DepartmentRoomAccessDTO = {
  departmentId: number;
  roomId: number;
  allowed: boolean;
  departmentName?: string | null;
  roomName?: string | null;
};
