// Test harness only. Bind AWS's unmodified DynamoDB Local to loopback before start.
import org.eclipse.jetty.server.Server;
import org.eclipse.jetty.server.ServerConnector;
import software.amazon.dynamodb.services.local.main.ServerRunner;

public class DynamoLoopback {
    public static void main(String[] args) throws Exception {
        var local = ServerRunner.createServerFromCommandLineArgs(new String[] {
            "-inMemory", "-sharedDb", "-disableTelemetry", "-port", args[0],
            "-cors", "http://127.0.0.1"
        });
        var field = local.getClass().getDeclaredField("server");
        field.setAccessible(true);
        var server = (Server)field.get(local);
        for (var connector : server.getConnectors()) {
            if (!(connector instanceof ServerConnector)) throw new IllegalStateException("Unexpected connector");
            ((ServerConnector)connector).setHost("127.0.0.1");
        }
        local.start();
        local.join();
    }
}
