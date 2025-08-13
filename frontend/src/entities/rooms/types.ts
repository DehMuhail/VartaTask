export type RoomReadDTO = {
  id: number;
  name: string;
  isMainGate: boolean;
  eventsCount: number;
};

export type RoomCreateDTO = {
  name: string;
  isMainGate: boolean;
};
