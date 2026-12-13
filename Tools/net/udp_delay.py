"""Retrasa los paquetes UDP entre un cliente y un host del mismo equipo, para probar con latencia.

Uso: python udp_delay.py <puerto de entrada> <puerto del host> <ms por sentido> [segundos de vida]
El cliente se conecta al puerto de entrada. Solo escucha en 127.0.0.1.
"""
import heapq, random, select, socket, sys, time

listen, host, delay = int(sys.argv[1]), int(sys.argv[2]), float(sys.argv[3]) / 1000
until = time.perf_counter() + (float(sys.argv[4]) if len(sys.argv) > 4 else 600)
front = socket.socket(socket.AF_INET, socket.SOCK_DGRAM); front.bind(("127.0.0.1", listen))
back = socket.socket(socket.AF_INET, socket.SOCK_DGRAM); back.bind(("127.0.0.1", 0))
client, queue, n, sent = None, [], 0, 0
while time.perf_counter() < until:
    wait = max(0.0, min(0.002, queue[0][0] - time.perf_counter())) if queue else 0.002
    for s in select.select([front, back], [], [], wait)[0]:
        try: data, source = s.recvfrom(65535)
        except ConnectionResetError: continue  # Windows avisa así de que el otro lado aún no escucha
        if s is front: client = source
        n += 1
        heapq.heappush(queue, (time.perf_counter() + delay + random.uniform(0, delay * 0.1), n, s is front, data))
    while queue and queue[0][0] <= time.perf_counter():
        _, _, to_host, data = heapq.heappop(queue)
        if to_host: back.sendto(data, ("127.0.0.1", host))
        elif client: front.sendto(data, client)
        sent += 1
print(f"{sent} paquetes, {delay*1000:.0f} ms por sentido")
