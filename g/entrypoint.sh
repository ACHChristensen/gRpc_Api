# Wait for gRPCApi to be ready
echo "gRPCApi: Waiting for MySQL to be ready..."
until nc -z -v -w30 mysql 3306 2>&1; do
  echo 'gRPCApi: Waiting for MySQL...'
  sleep 1
done

echo "gRPCApi: MySQL is ready!"
echo "gRPCApi: Starting application..."

# Run the application
exec dotnet g.dll
