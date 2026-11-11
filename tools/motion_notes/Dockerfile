FROM python:3.12-slim
WORKDIR /app
COPY tools/motion_notes/gateway.py tools/motion_notes/judge_service.py ./
COPY Assets/GhostLab/Resources/SO101/run.json ./run.json
RUN mkdir -p /data && chown 10001:10001 /data
USER 10001:10001
ENV PYTHONDONTWRITEBYTECODE=1 PYTHONUNBUFFERED=1 GHOSTLAB_BIND=0.0.0.0 PORT=8080
EXPOSE 8080
CMD ["python", "judge_service.py"]
